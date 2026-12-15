using System.Runtime.InteropServices;

namespace CSInputs.Structs.Input;

internal struct RawInput
{
	[StructLayout(LayoutKind.Explicit)]
	internal struct Union
	{
		[FieldOffset(0)]
		internal RawMouse Mouse;

		[FieldOffset(0)]
		internal RawKeyboard Keyboard;
	}

	internal RawInputHeader Header;

	internal Union Data;
}
