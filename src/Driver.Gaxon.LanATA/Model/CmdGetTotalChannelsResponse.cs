namespace Driver.Gaxon.LanATA.Model;

[AtaMessage("cmd_get_totalchannels")]
public class CmdGetTotalChannelsResponse : AtaCmdResponse
{
	public int GetChannelsCount()
	{
		return int.Parse(base.result);
	}
}
