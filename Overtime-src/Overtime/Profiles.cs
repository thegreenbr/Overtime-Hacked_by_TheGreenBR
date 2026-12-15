using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace Overtime;

public static class Profiles
{
	internal sealed record RecoveryCandidate(string Json, int ProfileCount, DateTime LastWriteUtc, string? PrimaryJson);

	public static readonly string PathName = Path.Combine(BuildFlavor.DataRoot, "profiles.json");

	internal static string PreviousPath => PathName + ".previous.bak";

	private static Macro M(string name, int bind, string kind, params int[] actions)
	{
		return new Macro
		{
			Name = name,
			Bind = bind,
			Kind = kind,
			Actions = actions
		};
	}

	private static int K(char c)
	{
		return c;
	}

	public static List<Profile> Defaults()
	{
		Profile profile = new Profile
		{
			Name = "General"
		};
		string text = "ZXCVFRTY";
		foreach (char c in text)
		{
			profile.Macros.Add(new Macro
			{
				Name = $"{c} repeat",
				Bind = c,
				Enabled = true,
				Actions = new int[1] { c }
			});
		}
		profile.Macros.Add(M("M1 Double Click", 0, "burst", 1, 1));
		profile.Macros.Add(M("M1 Triple Click", 0, "burst", 1, 1, 1));
		int i = 1;
		List<Profile> list = new List<Profile>(i);
		CollectionsMarshal.SetCount(list, i);
		CollectionsMarshal.AsSpan(list)[0] = profile;
		return list;
	}

	public static List<Profile> Load()
	{
		if (!File.Exists(PathName))
		{
			if (File.Exists(PreviousPath))
			{
				throw new IOException("Profile file is missing. A previous profile backup is available; recovery is required.");
			}
			return Defaults();
		}
		List<Profile> list = ReadValidated(PathName);
		CheckPendingMigrations();
		string path = PathName + ".tgm086";
		if (!File.Exists(path))
		{
			PrepareMigrationBackup(PathName + ".pre086.bak");
			ApplyTgmPresets(list);
			WriteProfiles(list, migration: true);
			File.WriteAllText(path, "0.8.6");
		}
		if (!File.Exists(PathName + ".refine0971"))
		{
			PrepareMigrationBackup(PathName + ".pre0971.bak");
			RefineBuiltIns(list);
			WriteProfiles(list, migration: true);
			File.WriteAllText(PathName + ".refine0971", "0.9.7.1");
		}
		if (!File.Exists(PathName + ".cleanup0973"))
		{
			PrepareMigrationBackup(PathName + ".pre0973.bak");
			Cleanup0973(list);
			WriteProfiles(list, migration: true);
			File.WriteAllText(PathName + ".cleanup0973", "0.9.7.3");
		}
		else
		{
			Cleanup0973(list);
		}
		if (!File.Exists(PathName + ".pre0974.bak"))
		{
			File.Copy(PathName, PathName + ".pre0974.bak", overwrite: false);
		}
		list.FirstOrDefault((Profile profile) => profile.IsControl)?.Macros.RemoveAll((Macro m) => m.Kind == "hold" && m.Actions.Length == 1 && ((m.Name == "Hold Z" && m.Actions[0] == 90) || (m.Name == "Hold X" && m.Actions[0] == 88)));
		return list;
	}

	private static void CheckPendingMigrations()
	{
		(string, string)[] array = new (string, string)[3]
		{
			(".tgm086", ".pre086.bak"),
			(".refine0971", ".pre0971.bak"),
			(".cleanup0973", ".pre0973.bak")
		};
		for (int i = 0; i < array.Length; i++)
		{
			var (text, text2) = array[i];
			if (!File.Exists(PathName + text) && File.Exists(PathName + text2) && !File.ReadAllBytes(PathName).SequenceEqual(File.ReadAllBytes(PathName + text2)))
			{
				throw new IOException("An incomplete profile migration requires recovery. Original profiles and migration backup were preserved.");
			}
		}
	}

	private static void PrepareMigrationBackup(string backup)
	{
		if (!File.Exists(backup))
		{
			File.Copy(PathName, backup, overwrite: false);
		}
		else if (!File.ReadAllBytes(PathName).SequenceEqual(File.ReadAllBytes(backup)))
		{
			throw new IOException("An incomplete profile migration requires recovery. Original profiles and migration backup were preserved.");
		}
	}

	internal static void ValidateStructure(List<Profile> profiles)
	{
		if (profiles.Count == 0 || profiles[0] == null || profiles[0].Name != "General" || profiles[0].Custom)
		{
			throw new IOException("Invalid profile data: missing General profile.");
		}
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		for (int i = 0; i < profiles.Count; i++)
		{
			Profile profile = profiles[i];
			if (profile == null || string.IsNullOrWhiteSpace(profile.Name) || !hashSet.Add(profile.Name) || profile.Macros == null)
			{
				throw new IOException($"Invalid profile data at profile {i + 1}.");
			}
			if (profile.AnchorTemplate != null && (!profile.IsControl || !profile.AnchorTemplate.Valid))
			{
				throw new IOException("Invalid contextual hold settings.");
			}
			for (int j = 0; j < profile.Macros.Count; j++)
			{
				Macro macro = profile.Macros[j];
				if (macro == null || string.IsNullOrWhiteSpace(macro.Name) || macro.Kind == null || macro.Actions == null || macro.WaitAfter == null)
				{
					throw new IOException($"Invalid profile data at profile {i + 1}, action {j + 1}.");
				}
			}
		}
	}

	private static void ApplyTgmPresets(List<Profile> profiles)
	{
		HashSet<int> general = (from m in profiles[0].Macros
			where m.Enabled
			select m.Bind).ToHashSet();
		Patch("Portal", new Macro[3]
		{
			M("Hold Z", 6, "hold", 90),
			M("Hold X", 5, "hold", 88),
			new Macro
			{
				Name = "C Long",
				Bind = 71,
				Kind = "repeat",
				Actions = new int[3] { 70, 49, 67 },
				WaitAfter = new int[3] { 0, 5, 0 }
			}
		});
		Patch("Control", new Macro[1] { M("Control FX", 160, "repeat", 70, 88) });
		Patch("Sound", new Macro[3]
		{
			new Macro
			{
				Name = "Flail X + Style C",
				Bind = 5,
				Kind = "repeat",
				Actions = new int[3] { 88, 49, 67 },
				WaitAfter = new int[3] { 0, 1, 0 }
			},
			new Macro
			{
				Name = "Flail X + Sound X",
				Bind = 6,
				Kind = "repeat",
				Actions = new int[3] { 88, 50, 88 },
				WaitAfter = new int[3] { 0, 115, 0 }
			},
			new Macro
			{
				Name = "Flail X + Sound C",
				Bind = 160,
				Kind = "repeat",
				Actions = new int[3] { 88, 50, 67 },
				WaitAfter = new int[3] { 0, 10, 0 }
			}
		});
		void Patch(string profile, params Macro[] source)
		{
			Profile profile2 = profiles.FirstOrDefault((Profile x) => !x.Custom && x.Name == profile);
			if (profile2 != null)
			{
				HashSet<string> names = source.Select((Macro macro) => macro.Name).ToHashSet();
				HashSet<int> hashSet = general.Concat(from macro in profile2.Macros
					where macro.Enabled && !names.Contains(macro.Name)
					select macro.Bind).ToHashSet();
				foreach (Macro m in source)
				{
					m.Enabled = m.Bind > 0 && hashSet.Add(m.Bind);
					int num2 = profile2.Macros.FindIndex((Macro x) => x.Name == m.Name);
					if (num2 < 0)
					{
						profile2.Macros.Add(m);
					}
					else
					{
						profile2.Macros[num2] = m;
					}
				}
			}
		}
	}

	public static bool HasSequenceWait(Profile p, Macro m)
	{
		if (!p.Custom && m.Kind == "repeat" && m.Actions.Length == 3)
		{
			if (!(p.Name == "Sound") || (!(m.Name == "Flail X + Style C") && !(m.Name == "Flail X + Sound X") && !(m.Name == "Flail X + Sound C")))
			{
				if (p.Name == "Rumble")
				{
					return m.Name == "Lightning F + Style C";
				}
				return false;
			}
			return true;
		}
		return false;
	}

	public static void SetSequenceWait(Macro m, int ms)
	{
		int[] array = new int[m.Actions.Length];
		Array.Copy(m.WaitAfter, array, Math.Min(m.WaitAfter.Length, array.Length));
		array[1] = Math.Clamp(ms, 0, 5000);
		m.WaitAfter = array;
	}

	private static void RefineBuiltIns(List<Profile> profiles)
	{
		profiles.FirstOrDefault((Profile profile) => !profile.Custom && profile.Name == "Control")?.Macros.RemoveAll((Macro macro) =>
		{
			switch (macro.Name)
			{
			case "Control F1Z":
			case "Control F1X":
			case "Control F1C":
				return true;
			default:
				return false;
			}
		});
		foreach (Profile p in profiles)
		{
			foreach (Macro item in p.Macros.Where((Macro m2) => HasSequenceWait(p, m2)))
			{
				if (item.WaitAfter.Length < 2)
				{
					Macro m = item;
					SetSequenceWait(m, item.Name switch
					{
						"Flail X + Style C" => 1, 
						"Flail X + Sound X" => 115, 
						"Flail X + Sound C" => 10, 
						_ => 15, 
					});
				}
			}
		}
	}

	private static void Cleanup0973(List<Profile> profiles)
	{
		profiles.RemoveAll((Profile p) => !p.Custom && p.Name.Equals("Diamond", StringComparison.OrdinalIgnoreCase));
		foreach (Macro item in profiles[0].Macros.Where((Macro m) => m.IsBasicRepeat))
		{
			item.Delay = 30;
		}
	}

	private static List<Profile> ParseValidated(string json)
	{
		List<Profile>? list = JsonSerializer.Deserialize<List<Profile>>(json) ?? throw new IOException("Empty profile file");
		ValidateStructure(list);
		return list;
	}

	private static List<Profile> ReadValidated(string path)
	{
		return ParseValidated(File.ReadAllText(path));
	}

	internal static RecoveryCandidate InspectRecovery()
	{
		(string, string)[] array = new (string, string)[3]
		{
			(".tgm086", "0.8.6"),
			(".refine0971", "0.9.7.1"),
			(".cleanup0973", "0.9.7.3")
		};
		for (int i = 0; i < array.Length; i++)
		{
			var (text, text2) = array[i];
			if (!File.Exists(PathName + text) || File.ReadAllText(PathName + text).Trim() != text2)
			{
				throw new IOException("Migration state is incomplete. Manual recovery is required.");
			}
		}
		string text3;
		try
		{
			text3 = File.ReadAllText(PathName);
		}
		catch (FileNotFoundException)
		{
			text3 = null;
		}
		if (text3 != null)
		{
			bool flag = false;
			try
			{
				ParseValidated(text3);
			}
			catch (JsonException)
			{
				flag = true;
			}
			catch (IOException)
			{
				flag = true;
			}
			if (!flag)
			{
				throw new IOException("The current profile file is readable. Automatic replacement is not appropriate.");
			}
		}
		string json = File.ReadAllText(PreviousPath);
		List<Profile> list = ParseValidated(json);
		return new RecoveryCandidate(json, list.Count, File.GetLastWriteTimeUtc(PreviousPath), text3);
	}

	internal static string? RestorePreviousBackup(RecoveryCandidate approved)
	{
		RecoveryCandidate recoveryCandidate = InspectRecovery();
		if (recoveryCandidate != approved)
		{
			throw new IOException("Profile files changed after confirmation. Restart and review recovery again.");
		}
		string text = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + "-" + Guid.NewGuid().ToString("N");
		string text2 = PathName + ".recovery-" + text + ".tmp";
		string text3 = PathName + ".recovery-" + text + ".bak";
		try
		{
			using (FileStream fileStream = new FileStream(text2, FileMode.CreateNew, FileAccess.Write, FileShare.None))
			{
				fileStream.Write(Encoding.UTF8.GetBytes(recoveryCandidate.Json));
				fileStream.Flush(flushToDisk: true);
			}
			ReadValidated(text2);
			if (InspectRecovery() != recoveryCandidate)
			{
				throw new IOException("Profile files changed during recovery.");
			}
			if (recoveryCandidate.PrimaryJson == null)
			{
				File.Move(text2, PathName, overwrite: false);
				return null;
			}
			File.Replace(text2, PathName, text3);
			return text3;
		}
		finally
		{
			try
			{
				if (File.Exists(text2))
				{
					File.Delete(text2);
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

	public static void Save(List<Profile> p)
	{
		WriteProfiles(p, migration: false);
	}

	private static void WriteProfiles(List<Profile> p, bool migration)
	{
		ValidateStructure(p);
		Directory.CreateDirectory(Path.GetDirectoryName(PathName));
		bool flag = !File.Exists(PathName);
		if (flag && File.Exists(PreviousPath))
		{
			throw new IOException("Profile file is missing. Preserve the previous backup and recover before saving.");
		}
		if (!flag)
		{
			ReadValidated(PathName);
			if (!migration)
			{
				CheckPendingMigrations();
			}
		}
		byte[] array = JsonSerializer.SerializeToUtf8Bytes(p, new JsonSerializerOptions
		{
			WriteIndented = true
		});
		if (!flag && File.ReadAllBytes(PathName).SequenceEqual(array))
		{
			return;
		}
		string text = PathName + "." + Guid.NewGuid().ToString("N") + ".tmp";
		try
		{
			using (FileStream fileStream = new FileStream(text, FileMode.CreateNew, FileAccess.Write, FileShare.None))
			{
				fileStream.Write(array);
				fileStream.Flush(flushToDisk: true);
			}
			ReadValidated(text);
			if (flag)
			{
				File.WriteAllText(PathName + ".tgm086", "0.8.6");
				File.WriteAllText(PathName + ".refine0971", "0.9.7.1");
				File.WriteAllText(PathName + ".cleanup0973", "0.9.7.3");
				File.Move(text, PathName, overwrite: false);
			}
			else if (migration)
			{
				File.Move(text, PathName, overwrite: true);
			}
			else
			{
				File.Replace(text, PathName, PreviousPath);
			}
		}
		finally
		{
			try
			{
				if (File.Exists(text))
				{
					File.Delete(text);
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
}
