using System;
using System.Collections.Generic;
using System.IO;
using System.Media;
using System.Windows;

namespace Overtime;

public static class Feedback
{
	private static readonly Dictionary<string, SoundPlayer> players = new Dictionary<string, SoundPlayer>();

	public static bool Lifecycle { get; set; } = true;

	public static bool Engine { get; set; } = true;

	private static string SettingsPath => Path.Combine(Path.GetDirectoryName(Profiles.PathName), "sound.txt");

	public static void Load()
	{
		try
		{
			if (File.Exists(SettingsPath))
			{
				string[] array = File.ReadAllLines(SettingsPath);
				if (array.Length == 2 && bool.TryParse(array[0], out var result) && bool.TryParse(array[1], out var result2))
				{
					Lifecycle = result;
					Engine = result2;
				}
			}
		}
		catch (IOException)
		{
		}
		catch (UnauthorizedAccessException)
		{
		}
	}

	public static void Save()
	{
		Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
		string text = SettingsPath + ".tmp";
		File.WriteAllLines(text, new string[2]
		{
			Lifecycle.ToString(),
			Engine.ToString()
		});
		File.Move(text, SettingsPath, overwrite: true);
	}

	public static void Play(string name, bool preview = false, bool sync = false)
	{
		bool flag = !preview;
		if (flag)
		{
			bool flag2 = ((name == "Open" || name == "Close") ? true : false);
			flag = (flag2 ? (!Lifecycle) : (!Engine));
		}
		if (flag)
		{
			return;
		}
		try
		{
			if (!players.TryGetValue(name, out SoundPlayer value))
			{
				using Stream stream = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/" + name + ".wav")).Stream;
				MemoryStream memoryStream = new MemoryStream();
				SoundPlayer soundPlayer = null;
				try
				{
					stream.CopyTo(memoryStream);
					memoryStream.Position = 0L;
					soundPlayer = new SoundPlayer(memoryStream);
					soundPlayer.Load();
					players.Add(name, soundPlayer);
					value = soundPlayer;
				}
				catch
				{
					try
					{
						soundPlayer?.Dispose();
					}
					finally
					{
						memoryStream.Dispose();
					}
					throw;
				}
			}
			if (sync)
			{
				value.PlaySync();
			}
			else
			{
				value.Play();
			}
		}
		catch (Exception)
		{
		}
	}

	public static void Dispose()
	{
		foreach (SoundPlayer value in players.Values)
		{
			Stream stream = value.Stream;
			try
			{
				value.Stop();
			}
			catch (Exception ex)
			{
				DiagnosticsLog.Error("Stop audio", ex);
			}
			try
			{
				value.Dispose();
			}
			catch (Exception ex2)
			{
				DiagnosticsLog.Error("Dispose audio player", ex2);
			}
			try
			{
				stream?.Dispose();
			}
			catch (Exception ex3)
			{
				DiagnosticsLog.Error("Dispose audio stream", ex3);
			}
		}
		players.Clear();
	}
}
