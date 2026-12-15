using System.Runtime.InteropServices;
using System.Threading;
using CSInputs.Enums;
using CSInputs.NativeMethods;
using CSInputs.Structs;
using CSInputs.Structs.Input;

namespace CSInputs.SendInput;

public static class Keyboard
{
	public static void Send(KeyboardKeys key)
	{
		Send(key, KeyFlags.KeyDown);
		Thread.Sleep(1);
		Send(key, KeyFlags.KeyUp);
	}

	public static void Send(KeyboardKeys key, KeyFlags flags)
	{
		uint num = 0u;
		switch (flags)
		{
		case KeyFlags.KeyDown:
			num = 8u;
			break;
		case KeyFlags.KeyUp:
			num = 10u;
			break;
		}
		if (key == KeyboardKeys.LeftWindows || key == KeyboardKeys.RightWindows || key == KeyboardKeys.Left || key == KeyboardKeys.Right || key == KeyboardKeys.Up || key == KeyboardKeys.Down || key == KeyboardKeys.Insert || key == KeyboardKeys.Delete || key == KeyboardKeys.Home || key == KeyboardKeys.End || key == KeyboardKeys.PageUp || key == KeyboardKeys.PageDown || key == KeyboardKeys.NumEnter || key == KeyboardKeys.RightControl || key == KeyboardKeys.LeftWindows || key == KeyboardKeys.RightWindows)
		{
			num |= 1;
		}
		Input input = default;
		Union data = new Union
		{
			keyboardInput = new KeyboardInput
			{
				wVk = (ushort)key,
				wScan = (ushort)User32.MapVirtualKey((uint)key, 0u),
				dwFlags = num,
				dwExtraInfo = User32.GetCSInputsMessage
			}
		};
		input.type = 1;
		input.Data = data;
		User32.SendInput(1u, new Input[1] { input }, Marshal.SizeOf(typeof(Input)));
	}

	public static void SendString(string text)
	{
		for (int i = 0; i < text.Length; i++)
		{
			SendChar(text[i]);
		}
	}

	public static void SendChar(char character)
	{
		Input[] array = new Input[2];
		Union data = new Union
		{
			keyboardInput = new KeyboardInput
			{
				wVk = 0,
				wScan = character,
				dwFlags = 4u,
				dwExtraInfo = User32.GetCSInputsMessage
			}
		};
		Union data2 = new Union
		{
			keyboardInput = new KeyboardInput
			{
				wVk = 0,
				wScan = character,
				dwFlags = 6u,
				dwExtraInfo = User32.GetCSInputsMessage
			}
		};
		array[0].type = 1;
		array[0].Data = data;
		array[1].type = 1;
		array[1].Data = data2;
		User32.SendInput(2u, array, Marshal.SizeOf(typeof(Input)));
	}
}
