namespace Driver.Gaxon.LanATA.Model;

[AtaMessage("cmd_get_status")]
public class CmdGetStatusResponse : AtaCmdResponse
{
	public AtaChannelStatus GetStatus()
	{
		return (AtaChannelStatus)int.Parse(base.result);
	}
}
