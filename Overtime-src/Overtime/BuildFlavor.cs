using System;
using System.IO;

namespace Overtime;

internal static class BuildFlavor
{
	internal const int SchedulerIntervalMs = 15;

	internal static bool DesktopQA => false;

	internal static string DataRoot => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), DesktopQA ? "Overtime-General-DesktopQA" : "Overtime-General");
}
