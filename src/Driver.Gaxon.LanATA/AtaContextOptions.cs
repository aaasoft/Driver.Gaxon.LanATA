using System;
using System.Text;

namespace Driver.Gaxon.LanATA;

public class AtaContextOptions
{
	public string Url { get; set; }

	public TimeSpan? ConnectTimeout { get; set; }

	public TimeSpan? KeepAliveInterval { get; set; }
}
