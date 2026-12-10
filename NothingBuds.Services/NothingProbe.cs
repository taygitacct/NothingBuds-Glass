using System;
using System.Threading;
using System.Threading.Tasks;
using NothingBuds.Bluetooth;

namespace NothingBuds.Services;

public static class NothingProbe
{
	public static async Task<bool> IsNothingDeviceAsync(string mac, int timeoutMs = 4500)
	{
		RfcommClient rf = new RfcommClient();
		TaskCompletionSource<bool> tcs;
		try
		{
			tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
			rf.FrameReceived += Handler;
			try
			{
				await Task.Run(() =>
				{
					rf.Connect(mac, 15, Math.Min(timeoutMs, 4000));
				});
				rf.Send(49159);
				using CancellationTokenSource cts = new CancellationTokenSource(timeoutMs);
				using (cts.Token.Register(() =>
				{
					tcs.TrySetResult(result: false);
				}))
				{
					return await tcs.Task;
				}
			}
			catch
			{
				return false;
			}
		}
		finally
		{
			if (rf != null)
			{
				((IDisposable)rf).Dispose();
			}
		}
		void Handler(ushort cmd, byte[] _)
		{
			if (cmd == 16391 || cmd == 57345)
			{
				tcs.TrySetResult(result: true);
			}
		}
	}
}
