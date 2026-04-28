namespace Driver.Gaxon.LanATA;

public enum AtaChannelStatus
{
	Init = -1,
	Unplugged,
	Idle,
	HookOff,
	Dial,
	Play,
	DialFinish
}
