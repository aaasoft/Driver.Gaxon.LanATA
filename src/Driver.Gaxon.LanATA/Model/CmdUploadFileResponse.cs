namespace Driver.Gaxon.LanATA.Model;

[AtaMessage("cmd_upload_file")]
public class CmdUploadFileResponse : AtaCmdResponse
{
	public string id { get; set; }
}
