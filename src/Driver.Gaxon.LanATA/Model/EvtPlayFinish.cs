namespace Driver.Gaxon.LanATA.Model;

[AtaMessage("evt_play_finish")]
public class EvtPlayFinish : AtaEvent
{
	public int GetTimes()
	{
		return int.Parse(base.result);
	}
}
