namespace Driver.Gaxon.LanATA.Model;

[AtaMessage("evt_play_timeout")]
public class EvtPlayTimeout : AtaEvent
{
	public int GetTime()
	{
		return int.Parse(base.result);
	}
}
