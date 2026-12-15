using System.Collections.Generic;
using System.Linq;

namespace Overtime;

internal static class BindScope
{
	internal sealed record Conflict(Macro Skipped, Macro Owner);

	internal sealed record Selection(List<Macro> Active, List<Conflict> Conflicts);

	internal static Selection Resolve(Profile general, Profile? selected)
	{
		List<Macro> active = new List<Macro>();
		List<Conflict> conflicts = new List<Conflict>();
		Dictionary<int, Macro> used = new Dictionary<int, Macro>();
		Add(general);
		if (selected != null && selected != general)
		{
			Add(selected);
		}
		return new Selection(active, conflicts);
		void Add(Profile profile)
		{
			foreach (Macro item in profile.Macros.Where((Macro m) => m.Enabled))
			{
				Macro value;
				if (item.Bind <= 0)
				{
					active.Add(item);
				}
				else if (used.TryGetValue(item.Bind, out value))
				{
					conflicts.Add(new Conflict(item, value));
				}
				else
				{
					used.Add(item.Bind, item);
					active.Add(item);
				}
			}
		}
	}
}
