using System.Collections.Generic;

namespace Driver.Gaxon.LanATA;

public class AtaCmdRequest : Dictionary<string, string>
{
	public AtaCmdRequest(string cmd, string channel = null, string data = null)
	{
		Add("cmd", cmd);
		if (!string.IsNullOrEmpty(channel))
		{
			Add("channel", channel);
		}
		if (!string.IsNullOrEmpty(data))
		{
			Add("data", data);
		}
	}
}
