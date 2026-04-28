namespace Driver.Gaxon.LanATA.Model;

public class AtaMessageReceivedEventArgs
{
	public AtaMessage Message { get; set; }

	public string RawData { get; set; }
}
