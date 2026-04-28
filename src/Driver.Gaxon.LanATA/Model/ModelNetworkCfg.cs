using System.ComponentModel;

namespace Driver.Gaxon.LanATA.Model;

public class ModelNetworkCfg
{
	[Category("网络")]
	[DisplayName("IP地址")]
	public string ip { get; set; }

	[Category("网络")]
	[DisplayName("子网掩码")]
	public string mask { get; set; }

	[Category("网络")]
	[DisplayName("网关")]
	public string gateway { get; set; }

	[Category("网络")]
	[DisplayName("DNS服务器")]
	public string dns { get; set; }

	[Category("网络")]
	[DisplayName("MAC地址")]
	public string mac { get; set; }
}
