using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using CSInputs.Enums;
using CSInputs.NativeMethods;
using CSInputs.Structs;
using CSInputs.Structs.Input;

namespace CSInputs.SendInput;

public static class Mouse
{
	public static void Send(MouseKeys key, short scrollAmount = 60)
	{
		Send(key, KeyFlags.KeyDown, Point.Empty, MousePositioning.Relative, scrollAmount);
		if (key == MouseKeys.MouseWheelForward || key == MouseKeys.MouseWheelRight)
		{
			Send(key, KeyFlags.KeyUp, Point.Empty, MousePositioning.Relative, scrollAmount);
		}
	}

	public static void Send(MouseKeys key, KeyFlags flag, short scrollAmount = 60)
	{
		Send(key, flag, Point.Empty, MousePositioning.Relative, scrollAmount);
	}

	public static void Send(MouseKeys key, Point mousePos, MousePositioning mouseMovement, short scrollAmount = 60)
	{
		Send(key, KeyFlags.KeyDown, mousePos, mouseMovement, scrollAmount);
		if (key != MouseKeys.MouseWheelForward || key != MouseKeys.MouseWheelRight)
		{
			Send(key, KeyFlags.KeyUp, mousePos, mouseMovement, scrollAmount);
		}
	}

	public static void Send(MouseKeys key, KeyFlags flags, Point mousePos, MousePositioning mouseMovement, short scrollAmount = 60)
	{
		if (scrollAmount < 0)
		{
			scrollAmount = Math.Abs(scrollAmount);
		}
		if (key != MouseKeys.MouseWheelForward && key != MouseKeys.MouseWheelRight)
		{
			scrollAmount *= -1;
		}
		key = ((key != MouseKeys.MouseWheelForward && key != MouseKeys.MouseWheelBackward) ? ((key != MouseKeys.MouseWheelLeft && key != MouseKeys.MouseWheelRight) ? ((flags == KeyFlags.KeyUp) ? ((MouseKeys)((int)key * 2)) : key) : ((MouseKeys)4096)) : MouseKeys.RI_MOUSE_HWHEEL);
		Input input = default;
		Union data = new Union
		{
			mouseInput = new MouseInput
			{
				mouseData = scrollAmount,
				dx = CalculateAbsoluteCoordinateX(mousePos.X, mouseMovement),
				dy = CalculateAbsoluteCoordinateY(mousePos.Y, mouseMovement),
				dwFlags = (uint)(((mouseMovement != MousePositioning.Absolute) ? 1 : 32769) | ((key != MouseKeys.RI_MOUSE_HWHEEL && key != (MouseKeys)4096) ? ((int)key * 2) : ((int)key))),
				dwExtraInfo = User32.GetCSInputsMessage
			}
		};
		input.Data = data;
		User32.SendInput(1u, new Input[1] { input }, Marshal.SizeOf(typeof(Input)));
	}

	public static void MoveTo(Point mousePos, MousePositioning mouseMovement)
	{
		Input input = default;
		Union data = new Union
		{
			mouseInput = new MouseInput
			{
				mouseData = 0,
				dx = CalculateAbsoluteCoordinateX(mousePos.X, mouseMovement),
				dy = CalculateAbsoluteCoordinateY(mousePos.Y, mouseMovement),
				dwFlags = ((mouseMovement != MousePositioning.Absolute) ? 1u : 32769u),
				dwExtraInfo = User32.GetCSInputsMessage
			}
		};
		input.Data = data;
		User32.SendInput(1u, new Input[1] { input }, Marshal.SizeOf(typeof(Input)));
	}

	private static int CalculateAbsoluteCoordinateY(int y, MousePositioning mouseMovement)
	{
		if (mouseMovement == MousePositioning.Absolute)
		{
			return (Screen.PrimaryScreen.Bounds.Y + y) * 65536 / Screen.PrimaryScreen.Bounds.Height;
		}
		return y;
	}

	private static int CalculateAbsoluteCoordinateX(int x, MousePositioning mouseMovement)
	{
		if (mouseMovement == MousePositioning.Absolute)
		{
			return (Screen.PrimaryScreen.Bounds.X + x) * 65536 / Screen.PrimaryScreen.Bounds.Width;
		}
		return x;
	}
}
