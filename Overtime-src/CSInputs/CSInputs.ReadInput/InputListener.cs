using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using CSInputs.Enums;
using CSInputs.NativeMethods;
using CSInputs.Structs;
using CSInputs.Structs.Input;

namespace CSInputs.ReadInput;

public class InputListener : NativeWindow
{
	public delegate void KeyboardDataDel(KeyboardData data, ref ModifierKey modifierKey);

	public delegate void MouseDataDel(MouseData data, ref ModifierKey modifierKey);

	private ModifierKey ModifierKeys;

	private readonly List<KeyboardKeys> keysAreDown = new List<KeyboardKeys>();

	private readonly bool NotifyKeyDownsOnce = true;

	private readonly bool IgnoreSelf = true;

	private Point LastCursorPos;

	public event KeyboardDataDel KeyboardInputs;

	public event MouseDataDel MouseInputs;

	public event MouseDataDel MouseMovements;

	public InputListener(bool notifyKeyDownsOnce = true, bool ignoreSelf = true)
	{
		NotifyKeyDownsOnce = notifyKeyDownsOnce;
		IgnoreSelf = ignoreSelf;
		CreateHandle(new CreateParams
		{
			X = 0,
			Y = 0,
			Width = 0,
			Height = 0,
			Style = 8388608
		});
		RegisterDevices(Handle);
		ModifierKeys = new ModifierKey(this);
	}

	private static void RegisterDevices(IntPtr handle)
	{
		RawInputDevice[] array = new RawInputDevice[2]
		{
			new RawInputDevice
			{
				Usage = 2,
				Flags = 256u,
				UsagePage = 1,
				HwndTarget = handle
			},
			new RawInputDevice
			{
				Usage = 6,
				Flags = 256u,
				UsagePage = 1,
				HwndTarget = handle
			}
		};
		User32.RegisterRawInputDevices(array, (uint)array.Length, (uint)Marshal.SizeOf(typeof(RawInputDevice)));
	}

	protected override void WndProc(ref Message m)
	{
		if (m.Msg == 255)
		{
			int pcbSize = Marshal.SizeOf(typeof(RawInput));
			int cbSizeHeader = Marshal.SizeOf(typeof(RawInputHeader));
			int rawInputData = User32.GetRawInputData(m.LParam, 268435459u, out var pData, ref pcbSize, cbSizeHeader);
			if (rawInputData < 0)
			{
				return;
			}
			if (KeyboardInputs != null && pData.Header.dwType == RawInputType.Keyboard && Enum.IsDefined(typeof(KeyboardKeys), pData.Data.Keyboard.VirtualKey))
			{
				if (IgnoreSelf && pData.Data.Keyboard.ExtraInformation == (int)User32.GetCSInputsMessage)
				{
					return;
				}
				if ((pData.Data.Keyboard.Flags & KeyFlags.KeyUp) != 0)
				{
					pData.Data.Keyboard.Flags = KeyFlags.KeyUp;
				}
				else
				{
					pData.Data.Keyboard.Flags = KeyFlags.KeyDown;
				}
				if (NotifyKeyDownsOnce && pData.Data.Keyboard.Flags == KeyFlags.KeyDown && keysAreDown.Contains(pData.Data.Keyboard.VirtualKey))
				{
					return;
				}
				if (NotifyKeyDownsOnce && pData.Data.Keyboard.Flags == KeyFlags.KeyDown && !keysAreDown.Contains(pData.Data.Keyboard.VirtualKey))
				{
					keysAreDown.Add(pData.Data.Keyboard.VirtualKey);
				}
				if (NotifyKeyDownsOnce && pData.Data.Keyboard.Flags == KeyFlags.KeyUp && keysAreDown.Contains(pData.Data.Keyboard.VirtualKey))
				{
					keysAreDown.Remove(pData.Data.Keyboard.VirtualKey);
				}
				if (pData.Data.Keyboard.VirtualKey == KeyboardKeys.Shift)
				{
					pData.Data.Keyboard.VirtualKey = ((pData.Data.Keyboard.MakeCode == 42) ? KeyboardKeys.LeftShift : KeyboardKeys.RightShift);
				}
				KeyboardInputs?.Invoke(new KeyboardData
				{
					Key = pData.Data.Keyboard.VirtualKey,
					Flags = pData.Data.Keyboard.Flags
				}, ref ModifierKeys);
			}
			if ((MouseMovements != null || MouseInputs != null) && pData.Header.dwType == RawInputType.Mouse)
			{
				if (IgnoreSelf && pData.Data.Mouse.ExtraInformation == (int)User32.GetCSInputsMessage)
				{
					return;
				}
				MouseData mouseData = new MouseData
				{
					PositionRelative = new Point(pData.Data.Mouse.LastX, pData.Data.Mouse.LastY),
					PositionAbsolute = Cursor.Position
				};
				if (pData.Data.Mouse.Buttons != MouseKeys.None)
				{
					int[,] array = new int[5, 3]
					{
						{ 1, 2, 1 },
						{ 4, 8, 4 },
						{ 16, 32, 16 },
						{ 64, 128, 64 },
						{ 256, 512, 256 }
					};
					if (pData.Data.Mouse.Buttons == MouseKeys.RI_MOUSE_WHEEL)
					{
						MouseData data = mouseData;
						short buttonData = pData.Data.Mouse.ButtonData;
						data.Key = ((buttonData > 0) ? MouseKeys.MouseWheelForward : MouseKeys.MouseWheelBackward);
						data.Flags = KeyFlags.KeyDown;
						MouseInputs?.Invoke(data, ref ModifierKeys);
						data.Flags = KeyFlags.KeyUp;
						MouseInputs?.Invoke(data, ref ModifierKeys);
					}
					if (pData.Data.Mouse.Buttons == MouseKeys.RI_MOUSE_HWHEEL)
					{
						MouseData data2 = mouseData;
						short buttonData2 = pData.Data.Mouse.ButtonData;
						data2.Key = ((buttonData2 > 0) ? MouseKeys.MouseWheelRight : MouseKeys.MouseWheelLeft);
						data2.Flags = KeyFlags.KeyDown;
						MouseInputs?.Invoke(data2, ref ModifierKeys);
						data2.Flags = KeyFlags.KeyUp;
						MouseInputs?.Invoke(data2, ref ModifierKeys);
					}
					for (int i = 0; i < array.GetLength(0); i++)
					{
						if (((uint)pData.Data.Mouse.Buttons & (uint)array[i, 0]) != 0)
						{
							MouseData data3 = mouseData;
							data3.Key = (MouseKeys)array[i, 2];
							data3.Flags = KeyFlags.KeyDown;
							MouseInputs?.Invoke(data3, ref ModifierKeys);
						}
						if (((uint)pData.Data.Mouse.Buttons & (uint)array[i, 1]) != 0)
						{
							MouseData data4 = mouseData;
							data4.Key = (MouseKeys)array[i, 2];
							data4.Flags = KeyFlags.KeyUp;
							MouseInputs?.Invoke(data4, ref ModifierKeys);
						}
					}
				}
				else if (pData.Data.Mouse.Buttons == MouseKeys.None && LastCursorPos != mouseData.PositionAbsolute)
				{
					LastCursorPos = mouseData.PositionAbsolute;
					MouseMovements?.Invoke(mouseData, ref ModifierKeys);
				}
			}
		}
		base.WndProc(ref m);
	}
}
