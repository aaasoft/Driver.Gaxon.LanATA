namespace Driver.Gaxon.LanATA.Model;

[AtaMessage("evt_status")]
public class EvtStatus : AtaEvent
{
	public AtaChannelStatus GetStatus()
	{
		return (AtaChannelStatus)int.Parse(base.result);
	}
}
