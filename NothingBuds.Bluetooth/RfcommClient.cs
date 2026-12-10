using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace NothingBuds.Bluetooth;

public sealed class RfcommClient : IDisposable
{
	private static class Native
	{
		internal struct timeval
		{
			public int tv_sec;

			public int tv_usec;
		}

		internal struct fd_set
		{
			public uint fd_count;

			[MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)]
			public nint[] fd_array;
		}

		[DllImport("ws2_32.dll", SetLastError = true)]
		internal static extern int WSAStartup(ushort version, byte[] data);

		[DllImport("ws2_32.dll", SetLastError = true)]
		internal static extern nint socket(int af, int type, int protocol);

		[DllImport("ws2_32.dll", SetLastError = true)]
		internal static extern int connect(nint s, byte[] addr, int namelen);

		[DllImport("ws2_32.dll", SetLastError = true)]
		internal static extern int send(nint s, byte[] buf, int len, int flags);

		[DllImport("ws2_32.dll", SetLastError = true)]
		internal static extern int recv(nint s, byte[] buf, int len, int flags);

		[DllImport("ws2_32.dll", SetLastError = true)]
		internal static extern int closesocket(nint s);

		[DllImport("ws2_32.dll", SetLastError = true)]
		internal static extern int shutdown(nint s, int how);

		[DllImport("ws2_32.dll", SetLastError = true)]
		internal static extern int ioctlsocket(nint s, int cmd, ref int argp);

		[DllImport("ws2_32.dll", SetLastError = true)]
		internal static extern int select(int nfds, nint readfds, ref fd_set writefds, nint exceptfds, ref timeval timeout);

		[DllImport("ws2_32.dll", SetLastError = true)]
		internal static extern int setsockopt(nint s, int level, int optname, ref int optval, int optlen);

		[DllImport("ws2_32.dll", SetLastError = true)]
		internal static extern int getsockopt(nint s, int level, int optname, ref int optval, ref int optlen);

		[DllImport("ws2_32.dll")]
		internal static extern int WSAGetLastError();
	}

	private static readonly nint InvalidSocket = new IntPtr(-1);

	private static bool _wsaUp;

	private static readonly object _wsaLock = new object();

	private nint _s = InvalidSocket;

	private Thread? _reader;

	private volatile bool _running;

	private readonly List<byte> _rx = new List<byte>();

	private readonly object _rxLock = new object();

	private readonly object _txLock = new object();

	private byte _opId;

	public bool Connected => _s != InvalidSocket;

	public string? RemoteMac { get; private set; }

	public int Channel { get; private set; } = 15;

	public event Action<ushort, byte[]>? FrameReceived;

	public event Action? Disconnected;

	private static void EnsureWsa()
	{
		lock (_wsaLock)
		{
			if (!_wsaUp)
			{
				byte[] data = new byte[512];
				int num = Native.WSAStartup(514, data);
				if (num != 0)
				{
					throw new IOException($"WSAStartup failed: {num}");
				}
				_wsaUp = true;
			}
		}
	}

	public void Connect(string mac, int channel = 15, int timeoutMs = 8000)
	{
		Disconnect();
		EnsureWsa();
		mac = BluetoothEndPoint.Normalize(mac);
		nint num = Native.socket(32, 1, 3);
		if (num == InvalidSocket)
		{
			throw new IOException($"socket() failed: {Native.WSAGetLastError()}");
		}
		int argp = 1;
		Native.ioctlsocket(num, -2147195266, ref argp);
		byte[] array = BluetoothEndPoint.ToSockaddr(mac, channel);
		if (Native.connect(num, array, array.Length) != 0)
		{
			int num2 = Native.WSAGetLastError();
			if (num2 != 10035)
			{
				Native.closesocket(num);
				throw new IOException($"RFCOMM connect to {mac}:{channel} failed (WSA {num2})");
			}
			Native.fd_set writefds = new Native.fd_set
			{
				fd_count = 1u,
				fd_array = new nint[64]
			};
			writefds.fd_array[0] = num;
			Native.timeval timeout = new Native.timeval
			{
				tv_sec = timeoutMs / 1000,
				tv_usec = timeoutMs % 1000 * 1000
			};
			if (Native.select(0, IntPtr.Zero, ref writefds, IntPtr.Zero, ref timeout) <= 0)
			{
				Native.closesocket(num);
				throw new TimeoutException($"RFCOMM connect to {mac}:{channel} timed out");
			}
			int optval = 0;
			int optlen = 4;
			Native.getsockopt(num, 65535, 4103, ref optval, ref optlen);
			if (optval != 0)
			{
				Native.closesocket(num);
				throw new IOException($"RFCOMM connect to {mac}:{channel} failed (SO_ERROR {optval})");
			}
		}
		argp = 0;
		Native.ioctlsocket(num, -2147195266, ref argp);
		int optval2 = 1000;
		Native.setsockopt(num, 65535, 4102, ref optval2, 4);
		Native.setsockopt(num, 65535, 4101, ref optval2, 4);
		_s = num;
		RemoteMac = mac;
		Channel = channel;
		_running = true;
		_reader = new Thread(ReadLoop)
		{
			IsBackground = true,
			Name = "rfcomm-reader"
		};
		_reader.Start();
	}

	public void Send(ushort command, ReadOnlySpan<byte> payload = default(ReadOnlySpan<byte>))
	{
		if (_s == InvalidSocket)
		{
			throw new InvalidOperationException("Not connected");
		}
		byte[] array;
		lock (_txLock)
		{
			_opId++;
			if (_opId == 0 || _opId >= 250)
			{
				_opId = 1;
			}
			array = NothingPacket.Build(command, payload, _opId);
		}
		lock (_txLock)
		{
			int num;
			for (int i = 0; i < array.Length; i += num)
			{
				byte[] array2 = array.AsSpan(i).ToArray();
				num = Native.send(_s, array2, array2.Length, 0);
				if (num <= 0)
				{
					throw new IOException($"send failed: {Native.WSAGetLastError()}");
				}
			}
		}
	}

	private void ReadLoop()
	{
		byte[] array = new byte[1024];
		try
		{
			while (_running && _s != InvalidSocket)
			{
				int num = Native.recv(_s, array, array.Length, 0);
				if (num > 0)
				{
					List<(ushort, byte[])> list = new List<(ushort, byte[])>();
					lock (_rxLock)
					{
						for (int i = 0; i < num; i++)
						{
							_rx.Add(array[i]);
						}
						while (true)
						{
							if (_rx.Count > 0 && _rx[0] != 85)
							{
								_rx.RemoveAt(0);
								continue;
							}
							if (_rx.Count < 10)
							{
								break;
							}
							int num2 = _rx[5];
							int num3 = 8 + num2 + 2;
							if (_rx.Count < num3)
							{
								break;
							}
							byte[] array2 = _rx.GetRange(0, num3).ToArray();
							_rx.RemoveRange(0, num3);
							if (NothingPacket.TryParse(array2, out ushort command, out byte _, out byte[] payload))
							{
								list.Add((command, payload));
							}
						}
						if (_rx.Count > 4096)
						{
							_rx.Clear();
						}
					}
					foreach (var (arg, arg2) in list)
					{
						try
						{
							FrameReceived?.Invoke(arg, arg2);
						}
						catch
						{
						}
					}
				}
				else
				{
					if (num == 0)
					{
						break;
					}
					int num4 = Native.WSAGetLastError();
					if (num4 != 10035 && num4 != 10060)
					{
						break;
					}
				}
			}
		}
		finally
		{
			_running = false;
			try
			{
				Disconnected?.Invoke();
			}
			catch
			{
			}
		}
	}

	public void Disconnect()
	{
		_running = false;
		nint num = Interlocked.Exchange(ref _s, InvalidSocket);
		if (num != InvalidSocket)
		{
			try
			{
				Native.shutdown(num, 2);
			}
			catch
			{
			}
			try
			{
				Native.closesocket(num);
			}
			catch
			{
			}
		}
		lock (_rxLock)
		{
			_rx.Clear();
		}
	}

	public void Dispose()
	{
		Disconnect();
	}
}
