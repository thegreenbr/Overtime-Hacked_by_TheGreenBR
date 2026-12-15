using System;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace Overtime;

public partial class App : Application
{
	[Serializable]
	[CompilerGenerated]
	private sealed class _003C_003Ec
	{
		public static readonly _003C_003Ec _003C_003E9 = new _003C_003Ec();

		public static DispatcherUnhandledExceptionEventHandler _003C_003E9__2_0;

		public static UnhandledExceptionEventHandler _003C_003E9__2_1;

		public static EventHandler<UnobservedTaskExceptionEventArgs> _003C_003E9__2_2;

		internal void _003COnStartup_003Eb__2_0(object _, DispatcherUnhandledExceptionEventArgs args)
		{
			DiagnosticsLog.Error("Unhandled UI exception", args.Exception);
		}

		internal void _003COnStartup_003Eb__2_1(object _, UnhandledExceptionEventArgs args)
		{
			if (args.ExceptionObject is Exception ex)
			{
				DiagnosticsLog.Error("Unhandled process exception", ex);
			}
			else
			{
				DiagnosticsLog.Write("ERROR", "Unhandled process exception (non-Exception object)");
			}
		}

		internal void _003COnStartup_003Eb__2_2(object? _, UnobservedTaskExceptionEventArgs args)
		{
			DiagnosticsLog.Error("Unobserved task exception", args.Exception);
		}
	}

	private Mutex? instance;

	private bool ownsInstance;

	protected override void OnStartup(StartupEventArgs e)
	{
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Expected Obj, but got Unknown
		instance = new Mutex(initiallyOwned: true, "Local\\Overtime.Desempate.SingleInstance", out var createdNew);
		ownsInstance = createdNew;
		if (!createdNew)
		{
			MessageBox.Show("Overtime is already running. Restore it from the Windows notification area.", "Overtime", MessageBoxButton.OK, MessageBoxImage.Asterisk);
			Shutdown();
			return;
		}
		DiagnosticsLog.Start();
		DispatcherUnhandledExceptionEventHandler val = _003C_003Ec._003C_003E9__2_0;
		if (val == null)
		{
			DispatcherUnhandledExceptionEventHandler val2 = (object _, DispatcherUnhandledExceptionEventArgs args) =>
			{
				DiagnosticsLog.Error("Unhandled UI exception", args.Exception);
			};
			_003C_003Ec._003C_003E9__2_0 = val2;
			val = val2;
		}
		DispatcherUnhandledException += val;
		AppDomain.CurrentDomain.UnhandledException += (object _, UnhandledExceptionEventArgs args) =>
		{
			if (args.ExceptionObject is Exception ex)
			{
				DiagnosticsLog.Error("Unhandled process exception", ex);
			}
			else
			{
				DiagnosticsLog.Write("ERROR", "Unhandled process exception (non-Exception object)");
			}
		};
		TaskScheduler.UnobservedTaskException += (object? _, UnobservedTaskExceptionEventArgs args) =>
		{
			DiagnosticsLog.Error("Unobserved task exception", args.Exception);
		};
		base.OnStartup(e);
	}

	protected override void OnExit(ExitEventArgs e)
	{
		try
		{
			if (ownsInstance)
			{
				try
				{
					DiagnosticsLog.Stop();
				}
				catch (Exception ex)
				{
					DiagnosticsLog.Error("Stop diagnostics", ex);
				}
				try
				{
					instance?.ReleaseMutex();
				}
				catch (Exception ex2)
				{
					DiagnosticsLog.Error("Release instance mutex", ex2);
				}
				ownsInstance = false;
			}
		}
		finally
		{
			try
			{
				instance?.Dispose();
			}
			catch (Exception ex3)
			{
				DiagnosticsLog.Error("Dispose instance mutex", ex3);
			}
			instance = null;
			base.OnExit(e);
		}
	}
}
