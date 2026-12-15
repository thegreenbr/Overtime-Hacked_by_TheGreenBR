using System;

namespace Overtime;

internal static class UpdateService
{
	internal static Version Installed => typeof(UpdateService).Assembly.GetName().Version ?? new Version(0, 0, 0, 0);
}
