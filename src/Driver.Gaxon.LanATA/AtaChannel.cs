using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace Driver.Gaxon.LanATA;

public class AtaChannel
{
	private AtaChannelStatus _Status = AtaChannelStatus.Init;

	public static Func<AtaChannel, string> ChannelNameTranslator { get; set; } = (AtaChannel channel) => $"Channel {int.Parse(channel.Id) + 1}";

	public string Id { get; set; }

	public string Name => ChannelNameTranslator(this);

	public AtaChannelStatus Status
	{
		get
		{
			return _Status;
		}
		set
		{
			_Status = value;
			switch (value)
			{
			case AtaChannelStatus.Init:
			case AtaChannelStatus.Unplugged:
			case AtaChannelStatus.Idle:
				Dtmf = null;
				break;
			case AtaChannelStatus.Play:
				PlayStatus = AtaPlayStatus.Playing;
				break;
			}
		}
	}

	public AtaPlayStatus PlayStatus { get; set; } = AtaPlayStatus.PlayFinish;

	public string Dtmf { get; set; }

	public async Task Wait(Func<bool> condition, int waitTimeout = 60000, int loopInterval = 100)
	{
		Stopwatch stopwatch = new Stopwatch();
		stopwatch.Start();
		try
		{
			while (true)
			{
				if (condition())
				{
					return;
				}
				if (stopwatch.ElapsedMilliseconds > waitTimeout)
				{
					break;
				}
				await Task.Delay(loopInterval).ConfigureAwait(continueOnCapturedContext: false);
			}
			throw new TimeoutException();
		}
		catch
		{
			throw;
		}
		finally
		{
			stopwatch.Stop();
		}
	}

	public async Task<string> WaitForDtmfChangedWhenPlaying()
	{
		string preDtmf = Dtmf;
		await Wait(delegate
		{
			if (Status != AtaChannelStatus.Play)
			{
				return true;
			}
			if (PlayStatus != AtaPlayStatus.Playing)
			{
				return true;
			}
			string dtmf = Dtmf;
			return (dtmf != null && !(dtmf == preDtmf)) ? true : false;
		}, int.MaxValue).ConfigureAwait(continueOnCapturedContext: false);
		if (string.IsNullOrEmpty(Dtmf))
		{
			return null;
		}
		if (string.IsNullOrEmpty(preDtmf))
		{
			return Dtmf;
		}
		return Dtmf.Substring(preDtmf.Length);
	}

	public async Task<string> WaitForDtmfChanged(int waitTimeout = 60000)
	{
		string preDtmf = Dtmf;
		await Wait(delegate
		{
			if (Status != AtaChannelStatus.Play)
			{
				return true;
			}
			string dtmf = Dtmf;
			return (dtmf != null && !(dtmf == preDtmf)) ? true : false;
		}, waitTimeout).ConfigureAwait(continueOnCapturedContext: false);
		if (string.IsNullOrEmpty(Dtmf))
		{
			return null;
		}
		if (string.IsNullOrEmpty(preDtmf))
		{
			return Dtmf;
		}
		return Dtmf.Substring(preDtmf.Length);
	}

	public async Task WaitForStatus(AtaChannelStatus status, int waitTimeout = 60000)
	{
		await Wait(() => Status == status, waitTimeout).ConfigureAwait(continueOnCapturedContext: false);
	}

	public override string ToString()
	{
		return "[" + Name + "]";
	}
}
