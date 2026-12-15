using System;

namespace CSInputs.Structs;

internal struct MouseInput
{
	public int dx;

	public int dy;

	public int mouseData;

	public uint dwFlags;

	public readonly uint time;

	public IntPtr dwExtraInfo;
}
