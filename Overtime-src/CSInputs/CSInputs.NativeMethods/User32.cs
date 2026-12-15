using System;
using System.Runtime.InteropServices;
using CSInputs.Structs.Input;

namespace CSInputs.NativeMethods;

internal class User32
{
	internal static IntPtr GetCSInputsMessage = (IntPtr)new Random().Next(1073741823, int.MaxValue);

	[DllImport("user32.dll")]
	internal static extern uint MapVirtualKey(uint uCode, uint uMapType);

	[DllImport("user32.dll")]
	internal static extern IntPtr GetMessageExtraInfo();

	[DllImport("user32.dll", SetLastError = true)]
	internal static extern uint SendInput(uint nInputs, Input[] pInputs, int cbSize);

	[DllImport("user32", SetLastError = true)]
	internal static extern bool RegisterRawInputDevices(RawInputDevice[] pRawInputDevices, uint uiNumDevices, uint cbSize);

	[DllImport("user32.dll")]
	internal static extern int GetRawInputData(IntPtr hRawInput, uint uiCommand, out RawInput pData, ref int pcbSize, int cbSizeHeader);
}
