using System;
using System.Windows;

namespace Overtime;

internal static class ProfileRecoveryDialog
{
	internal static void Show(Exception loadError)
	{
		Profiles.RecoveryCandidate recoveryCandidate;
		try
		{
			recoveryCandidate = Profiles.InspectRecovery();
		}
		catch (Exception ex)
		{
			DiagnosticsLog.Error("Inspect profile recovery", ex);
			MessageBox.Show("Existing profiles could not be loaded. Engine activation and profile saving are disabled.\n\nGuided recovery is unavailable: " + ex.Message + "\n\nKeep the original files and backups. Close Overtime, review the profile folder and restart after recovery.\n\nLoad error: " + loadError.Message, "Overtime / Profile Recovery", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			return;
		}
		if (MessageBox.Show("Existing profiles could not be loaded. A structurally valid previous snapshot is available.\n\n" + $"Profiles: {recoveryCandidate.ProfileCount}\nBackup date: {recoveryCandidate.LastWriteUtc.ToLocalTime():g}\n\n" + "Restore this snapshot? Your most recent edits may be lost. The previous backup will be retained; any damaged primary will be archived separately.\n\nThe engine will remain disabled until you restart Overtime.\n\nLoad error: " + loadError.Message, "Overtime / Profile Recovery", MessageBoxButton.YesNo, MessageBoxImage.Exclamation, MessageBoxResult.No) != MessageBoxResult.Yes)
		{
			return;
		}
		try
		{
			string text = Profiles.RestorePreviousBackup(recoveryCandidate);
			DiagnosticsLog.Write("INFO", "Previous profile snapshot restored; restart required.");
			MessageBox.Show("Previous snapshot restored. Close and reopen Overtime before using it.\n\n" + ((text == null) ? "The previous backup was retained." : ("The previous backup and damaged original were retained.\nArchive: " + text)), "Overtime / Profile Recovery", MessageBoxButton.OK, MessageBoxImage.Asterisk);
		}
		catch (Exception ex2)
		{
			DiagnosticsLog.Error("Restore previous profile backup", ex2);
			MessageBox.Show("Recovery failed. Keep all profile files and backups and review the folder before retrying.\n\n" + ex2.Message, "Overtime / Profile Recovery", MessageBoxButton.OK, MessageBoxImage.Hand);
		}
	}
}
