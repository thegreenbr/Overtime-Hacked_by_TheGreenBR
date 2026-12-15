using System;

namespace CSInputs.Structs.Input;

internal struct RawInputDevice
{
	public ushort UsagePage;

	public ushort Usage;

	public uint Flags;

	public IntPtr HwndTarget;
}
