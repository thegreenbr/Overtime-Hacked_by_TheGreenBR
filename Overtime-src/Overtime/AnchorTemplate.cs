using System;

namespace Overtime;

public sealed record AnchorTemplate(string Target, int X, int Y, int ClientWidth, int ClientHeight, uint Dpi, byte[] Rgb)
{
	internal bool Valid
	{
		get
		{
			if ((string.Equals(Target, "notepad", StringComparison.OrdinalIgnoreCase) || string.Equals(Target, "RobloxPlayerBeta", StringComparison.OrdinalIgnoreCase) || string.Equals(Target, "RobloxStudioBeta", StringComparison.OrdinalIgnoreCase)) && X >= 0 && Y >= 0 && X <= ClientWidth - 192 && Y <= ClientHeight - 24 && ClientWidth >= 192 && ClientHeight >= 24 && Dpi != 0 && Rgb != null)
			{
				return HasContrast(Rgb);
			}
			return false;
		}
	}

	internal const int Width = 192;

	internal const int Height = 24;

	internal const int Columns = 16;

	internal const int Rows = 5;

	internal static bool HasContrast(byte[] rgb)
	{
		if (rgb.Length != 240)
		{
			return false;
		}
		int num = 0;
		int num2 = 0;
		for (int i = 0; i < rgb.Length; i += 3)
		{
			int num3 = (rgb[i] + rgb[i + 1] + rgb[i + 2]) / 3;
			if (num3 > 170)
			{
				num++;
			}
			if (num3 < 80)
			{
				num2++;
			}
		}
		if (num >= 8)
		{
			return num2 >= 8;
		}
		return false;
	}
}
