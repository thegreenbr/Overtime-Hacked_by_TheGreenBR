using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace Overtime.Engine;

internal sealed class DesktopEngineHost : IDisposable
{
	private readonly Dispatcher ui = Dispatcher.CurrentDispatcher;

	private readonly Thread thread;

	private readonly Dispatcher owner;

	private readonly InputEngine core;

	private bool disposed;

	private long stopGeneration;

	private long acknowledgedStop;

	private long commandVersion;

	private bool pendingToggleOn;

	private long? deliveringToggle;

	private Action<int>? captureDelivery;

	public int ToggleKey { get; }

	public bool Active
	{
		get
		{
			if (!disposed)
			{
				return owner.Invoke<bool>((Func<bool>)(() => core.Active));
			}
			return false;
		}
	}

	public event Action? Emergency;

	public event Action? ToggleRequested;

	public event Action? ManualStop;

	public event Action<string>? Error;

	public event Action<string>? Diagnostic;

	internal DesktopEngineHost()
	{
		TaskCompletionSource<(Dispatcher, InputEngine)> ready = new TaskCompletionSource<(Dispatcher, InputEngine)>(TaskCreationOptions.RunContinuationsAsynchronously);
		thread = new Thread(() =>
		{
			try
			{
				Dispatcher currentDispatcher = Dispatcher.CurrentDispatcher;
				InputEngine engine = new InputEngine();
				try
				{
					engine.Capture = (int _) => false;
					engine.Emergency += () =>
					{
						NotifyStop(Emergency);
					};
					engine.ToggleRequested += () =>
					{
						if (engine.Active)
						{
							engine.Stop();
							NotifyStop(ManualStop);
						}
						else if (pendingToggleOn)
						{
							InvalidateToggle();
						}
						else
						{
							pendingToggleOn = true;
							long version = commandVersion;
							ui.BeginInvoke((Delegate)(Action)(() =>
							{
								if (!disposed && version == Interlocked.Read(in commandVersion))
								{
									deliveringToggle = version;
									try
									{
										ToggleRequested?.Invoke();
									}
									finally
									{
										deliveringToggle = null;
									}
								}
							}), Array.Empty<object>());
						}
					};
					engine.Error += (string message) =>
					{
						Error?.Invoke(message);
					};
					engine.Diagnostic += (string message) =>
					{
						Diagnostic?.Invoke(message);
					};
					ready.SetResult((currentDispatcher, engine));
					Dispatcher.Run();
				}
				finally
				{
					if (engine != null)
					{
						((IDisposable)engine).Dispose();
					}
				}
			}
			catch (Exception exception) when (!ready.Task.IsCompleted)
			{
				ready.SetException(exception);
			}
		})
		{
			Name = "Overtime input",
			IsBackground = true
		};
		thread.SetApartmentState(ApartmentState.STA);
		thread.Start();
		(Dispatcher, InputEngine) result = ready.Task.GetAwaiter().GetResult();
		owner = result.Item1;
		core = result.Item2;
		ToggleKey = core.ToggleKey;
	}

	public void Start(IEnumerable<Macro> macros, AnchorRules? anchor = null)
	{
		ui.VerifyAccess();
		ObjectDisposedException.ThrowIf(disposed, this);
		long expected = acknowledgedStop;
		long? toggle = deliveringToggle;
		Macro[] snapshot = macros.Select((Macro m) => m.Copy()).ToArray();
		owner.Invoke((Action)(() =>
		{
			if (expected == stopGeneration && (!toggle.HasValue || toggle == commandVersion))
			{
				InvalidateToggle();
				core.Start(snapshot);
				core.SetAnchor(anchor);
			}
		}));
	}

	private void InvalidateToggle()
	{
		pendingToggleOn = false;
		Interlocked.Increment(ref commandVersion);
	}

	private void NotifyStop(Action? notification)
	{
		InvalidateToggle();
		long generation = Interlocked.Increment(ref stopGeneration);
		notification?.Invoke();
		ui.BeginInvoke((Delegate)(Action)(() =>
		{
			acknowledgedStop = generation;
		}), Array.Empty<object>());
	}

	public void Stop()
	{
		ui.VerifyAccess();
		if (!disposed)
		{
			owner.Invoke((Action)(() =>
			{
				InvalidateToggle();
				core.Stop();
			}));
		}
	}

	internal void BeginCapture(nint window, Action<int> deliver)
	{
		ui.VerifyAccess();
		captureDelivery = deliver;
		int pending = 0;
		owner.Invoke((Action)(() =>
		{
			core.Capture = (int key) =>
			{
				if (GetForegroundWindow() != window)
				{
					return false;
				}
				if (Interlocked.Exchange(ref pending, 1) != 0)
				{
					return true;
				}
				long generation = stopGeneration;
				ui.BeginInvoke((Delegate)(Action)(() =>
				{
					Interlocked.Exchange(ref pending, 0);
					if (generation == Interlocked.Read(in stopGeneration) && (object)captureDelivery == deliver)
					{
						deliver(key);
					}
				}), Array.Empty<object>());
				return true;
			};
		}));
	}

	internal void EndCapture()
	{
		ui.VerifyAccess();
		captureDelivery = null;
		if (disposed)
		{
			return;
		}
		owner.Invoke((Action)(() =>
		{
			core.Capture = (int _) => false;
		}));
	}

	public void Dispose()
	{
		ui.VerifyAccess();
		if (disposed)
		{
			return;
		}
		disposed = true;
		captureDelivery = null;
		try
		{
			owner.Invoke((Action)(() =>
			{
				try
				{
					core.Dispose();
				}
				finally
				{
					owner.BeginInvokeShutdown((DispatcherPriority)10);
				}
			}));
		}
		finally
		{
			thread.Join();
		}
	}

	[DllImport("user32.dll")]
	private static extern nint GetForegroundWindow();
}
