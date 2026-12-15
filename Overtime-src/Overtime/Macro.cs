using System;
using System.Text.Json.Serialization;

namespace Overtime;

public sealed class Macro
{
	public string Name { get; set; } = "";

	public int Bind { get; set; }

	public int Delay { get; set; } = 30;

	public bool Enabled { get; set; }

	public string Kind { get; set; } = "repeat";

	public int[] Actions { get; set; } = Array.Empty<int>();

	public int[] WaitAfter { get; set; } = Array.Empty<int>();

	[JsonIgnore]
	public bool IsBasicRepeat
	{
		get
		{
			if (Kind == "repeat" && Actions.Length == 1 && "ZXCVFRTY".Contains((char)Actions[0]))
			{
				return Name == $"{(char)(ushort)Actions[0]} repeat";
			}
			return false;
		}
	}

	[JsonIgnore]
	public int EffectiveDelay
	{
		get
		{
			if (!IsBasicRepeat)
			{
				return 30;
			}
			return Delay;
		}
	}

	public int WaitAfterAt(int index)
	{
		if (index < 0 || index >= WaitAfter.Length)
		{
			return 0;
		}
		return Math.Clamp(WaitAfter[index], 0, 5000);
	}

	public Macro Copy()
	{
		return new Macro
		{
			Name = Name,
			Bind = Bind,
			Delay = Delay,
			Enabled = Enabled,
			Kind = Kind,
			Actions = (int[])Actions.Clone(),
			WaitAfter = (int[])WaitAfter.Clone()
		};
	}
}
