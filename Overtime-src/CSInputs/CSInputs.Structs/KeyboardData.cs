using CSInputs.Enums;

namespace CSInputs.Structs;

public struct KeyboardData
{
	public KeyboardKeys Key { get; set; }

	public KeyFlags Flags { get; set; }
}
