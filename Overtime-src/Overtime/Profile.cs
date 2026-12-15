using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Overtime;

public sealed class Profile
{
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	public AnchorTemplate? AnchorTemplate { get; set; }

	[JsonIgnore]
	public bool IsControl
	{
		get
		{
			if (!Custom)
			{
				return Name == "Control";
			}
			return false;
		}
	}

	public string Name { get; set; } = "";

	public bool Custom { get; set; }

	public List<Macro> Macros { get; set; } = new List<Macro>();
}
