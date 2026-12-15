using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Overtime.Engine;

namespace Overtime;

internal static class AnchorPixels
{
	private struct Rect
	{
		public int Left;

		public int Top;

		public int Right;

		public int Bottom;
	}

	internal static bool Matches(byte[] reference, byte[] sample)
	{
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		for (int i = 0; i < reference.Length; i += 3)
		{
			num += Math.Abs(reference[i] - sample[i]) + Math.Abs(reference[i + 1] - sample[i + 1]) + Math.Abs(reference[i + 2] - sample[i + 2]);
			if (reference[i] + reference[i + 1] + reference[i + 2] > 510)
			{
				num2++;
				if (sample[i] + sample[i + 1] + sample[i + 2] > 420)
				{
					num3++;
				}
			}
		}
		if (num2 >= 8 && num3 * 10 >= num2 * 9)
		{
			return num <= 12 * reference.Length;
		}
		return false;
	}

	internal static AnchorTemplate? Calibrate()
	{
		nint item = InputEngine.TestTarget().Window;
		if (item != 0)
		{
			return Read(item, null).Template;
		}
		return null;
	}

	internal static (AnchorReading Reading, AnchorTemplate? Template) Read(nint window, AnchorTemplate? template)
	{
		nint num = SetThreadDpiAwarenessContext(-4);
		try
		{
			if (num == 0 || window == 0 || GetForegroundWindow() != window || !GetClientRect(window, out var rect))
			{
				return default;
			}
			Point point = default;
			if (!ClientToScreen(window, ref point))
			{
				return default;
			}
			GetWindowThreadProcessId(window, out var pid);
			using Process process = Process.GetProcessById((int)pid);
			string processName = process.ProcessName;
			uint dpiForWindow = GetDpiForWindow(window);
			int num2;
			int num3;
			if (template == null)
			{
				if (!GetCursorPos(out var point2))
				{
					return default;
				}
				num2 = point2.X - point.X - 96;
				num3 = point2.Y - point.Y - 12;
			}
			else
			{
				if (!processName.Equals(template.Target, StringComparison.OrdinalIgnoreCase) || rect.Right != template.ClientWidth || rect.Bottom != template.ClientHeight || dpiForWindow != template.Dpi)
				{
					return default;
				}
				num2 = template.X;
				num3 = template.Y;
			}
			if (num2 < 0 || num3 < 0 || num2 > rect.Right - 192 || num3 > rect.Bottom - 24 || dpiForWindow == 0)
			{
				return default;
			}
			Rectangle rect2 = new Rectangle(point.X + num2, point.Y + num3, 192, 24);
			if (!Screen.FromRectangle(rect2).Bounds.Contains(rect2))
			{
				return default;
			}
			using Bitmap bitmap = new Bitmap(rect2.Width, rect2.Height, PixelFormat.Format32bppArgb);
			using (Graphics graphics = Graphics.FromImage(bitmap))
			{
				graphics.CopyFromScreen(rect2.Location, Point.Empty, rect2.Size, CopyPixelOperation.SourceCopy);
			}
			byte[] array = new byte[240];
			int num4 = 0;
			for (int i = 0; i < 5; i++)
			{
				for (int j = 0; j < 16; j++)
				{
					int num5 = (int)Math.Round((double)j * ((double)rect2.Width - 1.0) / 15.0);
					int num6 = (int)Math.Round((double)i * ((double)rect2.Height - 1.0) / 4.0);
					if (GetAncestor(WindowFromPoint(new Point(rect2.X + num5, rect2.Y + num6)), 2u) != window)
					{
						return default;
					}
					Color pixel = bitmap.GetPixel(num5, num6);
					array[num4++] = pixel.R;
					array[num4++] = pixel.G;
					array[num4++] = pixel.B;
				}
			}
			Point point3 = default;
			if (GetForegroundWindow() != window || !ClientToScreen(window, ref point3) || point3 != point)
			{
				return default;
			}
			if (template != null)
			{
				return (Reading: (!Matches(template.Rgb, array)) ? AnchorReading.Absent : AnchorReading.Present, Template: null);
			}
			return AnchorTemplate.HasContrast(array) ? (Reading: AnchorReading.Present, Template: new AnchorTemplate(processName, num2, num3, rect.Right, rect.Bottom, dpiForWindow, array)) : default((AnchorReading, AnchorTemplate));
		}
		catch (Exception ex) when ((ex is Win32Exception || ex is ExternalException || ex is ArgumentException || ex is InvalidOperationException) ? true : false)
		{
			return default;
		}
		finally
		{
			if (num != 0)
			{
				SetThreadDpiAwarenessContext(num);
			}
		}
	}

	[DllImport("user32")]
	private static extern nint SetThreadDpiAwarenessContext(nint context);

	[DllImport("user32")]
	private static extern nint GetForegroundWindow();

	[DllImport("user32")]
	private static extern uint GetWindowThreadProcessId(nint window, out uint pid);

	[DllImport("user32")]
	private static extern bool GetCursorPos(out Point point);

	[DllImport("user32")]
	private static extern bool ClientToScreen(nint window, ref Point point);

	[DllImport("user32")]
	private static extern bool GetClientRect(nint window, out Rect rect);

	[DllImport("user32")]
	private static extern uint GetDpiForWindow(nint window);

	[DllImport("user32")]
	private static extern nint WindowFromPoint(Point point);

	[DllImport("user32")]
	private static extern nint GetAncestor(nint window, uint flags);
}
