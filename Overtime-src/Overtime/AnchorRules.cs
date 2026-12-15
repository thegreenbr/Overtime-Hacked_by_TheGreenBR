using System.Collections.Generic;
using System.Linq;

namespace Overtime;

internal sealed class AnchorRules
{
	internal readonly AnchorTemplate Template;

	private readonly HashSet<int> binds;

	private AnchorRules(AnchorTemplate template, HashSet<int> binds)
	{
		Template = template;
		this.binds = binds;
	}

	internal static AnchorRules? Create(Profile? selected, IEnumerable<Macro> resolved)
	{
		if (selected != null && selected.IsControl)
		{
			AnchorTemplate anchorTemplate = selected.AnchorTemplate;
			if ((object)anchorTemplate != null && anchorTemplate.Valid)
			{
				HashSet<int> hashSet = (from m in resolved.Where((Macro m) =>
					{
						bool flag = m.Enabled && m.IsBasicRepeat;
						if (flag)
						{
							int num = m.Actions[0];
							bool flag2 = ((num == 88 || num == 90) ? true : false);
							flag = flag2;
						}
						return flag;
					})
					select m.Bind).ToHashSet();
				if (hashSet.Count != 0)
				{
					return new AnchorRules(selected.AnchorTemplate, hashSet);
				}
				return null;
			}
		}
		return null;
	}

	internal bool Includes(int bind)
	{
		return binds.Contains(bind);
	}
}
