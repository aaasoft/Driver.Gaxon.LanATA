namespace Driver.Gaxon.LanATA;

public class AtaConsts
{
	public const string evt_busytone = "evt_busytone";

	public const string evt_dtmf = "evt_dtmf";

	public const string evt_status = "evt_status";

	public const string evt_play_finish = "evt_play_finish";

	public const string evt_play_timeout = "evt_play_timeout";

	public const string cmd_invalid = "cmd_invalid";

	public const string cmd_get_networkcfg = "cmd_get_networkcfg";

	public const string cmd_get_status = "cmd_get_status";

	public const string cmd_get_totalchannels = "cmd_get_totalchannels";

	public const string cmd_set_networkcfg = "cmd_set_networkcfg";

	public const string cmd_set_reboot = "cmd_set_reboot";

	public const string cmd_upload_file = "cmd_upload_file";

	public const string cmd_offhook = "cmd_offhook";

	public const string cmd_dial = "cmd_dial";

	public const string cmd_play = "cmd_play";

	public const string cmd_onhook = "cmd_onhook";

	public const string cmd_set_fileid = "cmd_set_fileid";

	public const int VOICE_FILE_SAMPLES_PER_SECOND = 8000;

	public const int VOICE_FILE_BITS_PER_SAMPLE = 16;

	public const int VOICE_FILE_CHANNEL_COUNT = 1;

	public const int VOICE_FILE_BLOCK_ALIGN = 2;

	public const int VOICE_FILE_AVERAGE_BYTES_PER_SECOND = 16000;
}
