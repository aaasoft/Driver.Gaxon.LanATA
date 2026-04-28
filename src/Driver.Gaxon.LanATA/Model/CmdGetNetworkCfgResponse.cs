namespace Driver.Gaxon.LanATA.Model;

[AtaMessage("cmd_get_networkcfg")]
public class CmdGetNetworkCfgResponse : AtaCmdResponse
{
	public string ip { get; set; }

	public string mask { get; set; }

	public string gateway { get; set; }

	public string dns { get; set; }

	public string mac { get; set; }

	public ModelNetworkCfg ToModel()
	{
		return new ModelNetworkCfg
		{
			ip = ip,
			mask = mask,
			gateway = gateway,
			dns = dns,
			mac = mac
		};
	}
}
