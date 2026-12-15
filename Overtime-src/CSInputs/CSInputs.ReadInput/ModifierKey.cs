using CSInputs.Enums;
using CSInputs.Structs;

namespace CSInputs.ReadInput;

public class ModifierKey
{
	public bool LeftShift;

	public bool RightShift;

	public bool Control;

	public bool Alt;

	public bool LeftWindows;

	public bool RightWindows;

	public ModifierKey(InputListener listener)
	{
		listener.KeyboardInputs += Listener_KeyboardInputs;
	}

	private void Listener_KeyboardInputs(KeyboardData data, ref ModifierKey modifierKey)
	{
		switch (data.Key)
		{
		case KeyboardKeys.LeftShift:
			LeftShift = (data.Flags & KeyFlags.KeyUp) == 0;
			break;
		case KeyboardKeys.RightShift:
			RightShift = (data.Flags & KeyFlags.KeyUp) == 0;
			break;
		case KeyboardKeys.Ctrl:
			Control = (data.Flags & KeyFlags.KeyUp) == 0;
			break;
		case KeyboardKeys.Alt:
			Alt = (data.Flags & KeyFlags.KeyUp) == 0;
			break;
		case KeyboardKeys.LeftWindows:
			LeftWindows = (data.Flags & KeyFlags.KeyUp) == 0;
			break;
		case KeyboardKeys.RightWindows:
			RightWindows = (data.Flags & KeyFlags.KeyUp) == 0;
			break;
		}
	}
}
