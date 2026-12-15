using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Overtime;

public static class AppearanceTheme
{
	public const string Default = "#D0D0D0";

	private static string? cachedPath;

	private static BitmapImage? cachedImage;

	private static string Root => Path.GetDirectoryName(Profiles.PathName);

	private static string SettingsPath => Path.Combine(Root, "themes.json");

	public static ThemeSettings Current { get; private set; } = new ThemeSettings();

	public static Dictionary<string, ThemeSettings> Saved { get; private set; } = new Dictionary<string, ThemeSettings>(StringComparer.OrdinalIgnoreCase);

	private static void SetSolid(ResourceDictionary resources, string key, Color color)
	{
		if (!(resources[key] is SolidColorBrush solidColorBrush) || !(solidColorBrush.Color == color))
		{
			SolidColorBrush solidColorBrush2 = new SolidColorBrush(color);
			((Freezable)solidColorBrush2).Freeze();
			resources[key] = solidColorBrush2;
		}
	}

	private static void SetBackdrop(ResourceDictionary resources, BitmapImage? bitmap)
	{
		if (bitmap == null)
		{
			SetSolid(resources, "WindowBackdrop", Color.FromRgb(12, 12, 12));
		}
		else if (!(resources["WindowBackdrop"] is ImageBrush imageBrush) || imageBrush.ImageSource != bitmap)
		{
			ImageBrush imageBrush2 = new ImageBrush(bitmap)
			{
				Stretch = Stretch.UniformToFill,
				AlignmentX = AlignmentX.Center,
				AlignmentY = AlignmentY.Center
			};
			((Freezable)imageBrush2).Freeze();
			resources["WindowBackdrop"] = imageBrush2;
		}
	}

	private static bool TryColor(string value, out Color c)
	{
		c = Colors.Silver;
		value = value.Trim();
		if (value.Length != 7 || value[0] != '#' || !uint.TryParse(value.Substring(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var result))
		{
			return false;
		}
		c = Color.FromRgb((byte)(result >> 16), (byte)(result >> 8), (byte)result);
		return (0.2126 * (double)(int)c.R + 0.7152 * (double)(int)c.G + 0.0722 * (double)(int)c.B) / 255.0 >= 0.42;
	}

	private static BitmapImage Decode(Stream stream)
	{
		BitmapFrame bitmapFrame = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None).Frames[0];
		int pixelWidth = bitmapFrame.PixelWidth;
		int pixelHeight = bitmapFrame.PixelHeight;
		if (pixelWidth <= 0 || pixelHeight <= 0)
		{
			throw new IOException("Invalid image dimensions.");
		}
		stream.Position = 0L;
		BitmapImage bitmapImage = new BitmapImage();
		bitmapImage.BeginInit();
		bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
		if (pixelWidth >= pixelHeight && pixelWidth > 1600)
		{
			bitmapImage.DecodePixelWidth = 1600;
		}
		else if (pixelHeight > pixelWidth && pixelHeight > 1600)
		{
			bitmapImage.DecodePixelHeight = 1600;
		}
		bitmapImage.StreamSource = stream;
		bitmapImage.EndInit();
		((Freezable)bitmapImage).Freeze();
		return bitmapImage;
	}

	private static BitmapImage Decode(byte[] bytes)
	{
		using MemoryStream stream = new MemoryStream(bytes, writable: false);
		return Decode(stream);
	}

	private static BitmapImage DecodeFile(string path)
	{
		using FileStream fileStream = File.OpenRead(path);
		if (fileStream.Length <= 0 || fileStream.Length > 20971520)
		{
			throw new IOException("Use an image up to 20 MB.");
		}
		return Decode(fileStream);
	}

	private static byte[] ReadImage(string path)
	{
		using FileStream fileStream = File.OpenRead(path);
		long length = fileStream.Length;
		if (length <= 0 || length > 20971520)
		{
			throw new IOException("Use an image up to 20 MB.");
		}
		byte[] array = new byte[(int)length];
		fileStream.ReadExactly(array);
		if (fileStream.ReadByte() != -1)
		{
			throw new IOException("Image changed while reading.");
		}
		return array;
	}

	public static string ImportImage(string path)
	{
		byte[] array = ReadImage(path);
		byte[] array2 = SHA256.HashData(array);
		string text = Path.Combine(Root, "backgrounds");
		Directory.CreateDirectory(text);
		string text2 = Path.Combine(text, Convert.ToHexString(array2) + ".img");
		if (File.Exists(text2))
		{
			using FileStream fileStream = File.OpenRead(text2);
			if (fileStream.Length != array.Length || !SHA256.HashData(fileStream).SequenceEqual(array2))
			{
				throw new IOException("The stored background is damaged. Preserve it and review the background folder.");
			}
			if (cachedPath == text2 && cachedImage != null)
			{
				return text2;
			}
		}
		BitmapImage bitmapImage = Decode(array);
		if (!File.Exists(text2))
		{
			string text3 = text2 + "." + Guid.NewGuid().ToString("N") + ".tmp";
			try
			{
				using (FileStream fileStream2 = new FileStream(text3, FileMode.CreateNew, FileAccess.Write, FileShare.None))
				{
					fileStream2.Write(array);
					fileStream2.Flush(flushToDisk: true);
				}
				File.Move(text3, text2, overwrite: false);
			}
			finally
			{
				try
				{
					if (File.Exists(text3))
					{
						File.Delete(text3);
					}
				}
				catch (IOException)
				{
				}
				catch (UnauthorizedAccessException)
				{
				}
			}
		}
		cachedPath = text2;
		cachedImage = bitmapImage;
		return text2;
	}

	private static double Clamp(double d, double fallback, double min, double max)
	{
		if (!double.IsFinite(d))
		{
			return fallback;
		}
		return Math.Clamp(d, min, max);
	}

	public static bool TryApply(ThemeSettings t)
	{
		if (!TryColor(t.Accent, out var c))
		{
			return false;
		}
		t = t with
		{
			Accent = t.Accent.Trim().ToUpperInvariant(),
			Dim = Clamp(t.Dim, 0.65, 0.35, 0.95),
			PanelOpacity = Clamp(t.PanelOpacity, 0.88, 0.75, 1.0),
			AccentIntensity = Clamp(t.AccentIntensity, 0.13, 0.06, 0.3)
		};
		BitmapImage bitmapImage = null;
		if (!string.IsNullOrWhiteSpace(t.Background))
		{
			try
			{
				if (cachedPath != t.Background || cachedImage == null)
				{
					cachedImage = DecodeFile(t.Background);
					cachedPath = t.Background;
				}
				bitmapImage = cachedImage;
			}
			catch (Exception)
			{
				return false;
			}
		}
		Current = t;
		ResourceDictionary resources = Application.Current.Resources;
		SetSolid(resources, "Accent", c);
		SetSolid(resources, "AccentInk", Color.FromRgb(16, 16, 16));
		SetSolid(resources, "AccentSoft", Color.FromRgb(mix(c.R), mix(c.G), mix(c.B)));
		SetBackdrop(resources, bitmapImage);
		SetSolid(resources, "BackdropShade", Color.FromArgb((byte)((bitmapImage != null) ? ((byte)Math.Round(t.Dim * 255.0)) : 0), 0, 0, 0));
		byte a = ((bitmapImage == null) ? byte.MaxValue : ((byte)Math.Round(t.PanelOpacity * 255.0)));
		SetSolid(resources, "Surface", Color.FromArgb(a, 21, 21, 21));
		SetSolid(resources, "NavSurface", Color.FromArgb(a, 20, 20, 20));
		SetSolid(resources, "RowSurface", Color.FromArgb(a, 27, 27, 27));
		if (bitmapImage == null)
		{
			cachedPath = null;
			cachedImage = null;
		}
		return true;
		byte mix(byte n)
		{
			return (byte)(20.0 + (double)(int)n * t.AccentIntensity);
		}
	}

	public static void Load()
	{
		try
		{
			if (File.Exists(SettingsPath))
			{
				ThemeStore themeStore = JsonSerializer.Deserialize<ThemeStore>(File.ReadAllText(SettingsPath));
				if (themeStore != null)
				{
					Saved = new Dictionary<string, ThemeSettings>(themeStore.Saved, StringComparer.OrdinalIgnoreCase);
					if (!TryApply(themeStore.Active))
					{
						TryApply(themeStore.Active with
						{
							Background = ""
						});
					}
					return;
				}
			}
			string path = Path.Combine(Root, "appearance.txt");
			if (File.Exists(path))
			{
				TryApply(new ThemeSettings(File.ReadAllText(path).Trim()));
			}
		}
		catch (Exception)
		{
			TryApply(new ThemeSettings());
		}
	}

	public static void Save(Dictionary<string, ThemeSettings> saved)
	{
		Directory.CreateDirectory(Root);
		string text = SettingsPath + ".tmp";
		File.WriteAllText(text, JsonSerializer.Serialize(new ThemeStore
		{
			Active = Current,
			Saved = saved
		}, new JsonSerializerOptions
		{
			WriteIndented = true
		}));
		File.Move(text, SettingsPath, overwrite: true);
		Saved = new Dictionary<string, ThemeSettings>(saved, StringComparer.OrdinalIgnoreCase);
	}
}
