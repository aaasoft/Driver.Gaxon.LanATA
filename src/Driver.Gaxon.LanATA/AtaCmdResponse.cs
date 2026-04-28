namespace Driver.Gaxon.LanATA;

public class AtaCmdResponse : AtaMessage
{
	public bool IsSuccess()
	{
		return "-1" != base.result;
	}
}
