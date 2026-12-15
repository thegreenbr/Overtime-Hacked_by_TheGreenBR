using System.Drawing;
using CSInputs.Enums;

namespace CSInputs.Structs;

public struct MouseData
{
	public MouseKeys Key { get; set; }

	public KeyFlags Flags { get; set; }

	public Point PositionAbsolute { get; set; }

	public Point PositionRelative { get; set; }
}
