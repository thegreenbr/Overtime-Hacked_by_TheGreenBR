using CSInputs.Enums;

namespace CSInputs.Structs;

internal struct RawKeyboard
{
	public ushort MakeCode;

	public KeyFlags Flags;

	public ushort Reserved;

	public KeyboardKeys VirtualKey;

	public int Message;

	public int ExtraInformation;
}
