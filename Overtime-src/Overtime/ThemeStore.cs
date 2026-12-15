using System;
using System.Collections.Generic;

namespace Overtime;

public sealed class ThemeStore
{
	public ThemeSettings Active { get; set; } = new ThemeSettings();

	public Dictionary<string, ThemeSettings> Saved { get; set; } = new Dictionary<string, ThemeSettings>(StringComparer.OrdinalIgnoreCase);
}
