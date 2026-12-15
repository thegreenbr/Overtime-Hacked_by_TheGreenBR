using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Threading;
using CSInputs.Enums;
using CSInputs.SendInput;

namespace Overtime.Engine;

public sealed class InputEngine : IDisposable
{
	private sealed class Run(Macro macro)
	{
		public bool ObservedAnchor;

		public Macro M = macro;

		public int Index;

		public long Due;

		public bool Held;

		public bool Released;

		public bool Started;

		public bool Report;

		public int Pulse;

		public long ReleaseDue;

		public int BasicTaps;
	}

	private delegate nint HookProc(int code, nint w, nint l);

	private struct KData
	{
		public uint vk;

		public uint scan;

		public uint flags;

		public uint time;

		public nuint extra;
	}

	private struct MData
	{
		public int x;

		public int y;

		public uint data;

		public uint flags;

		public uint time;

		public nuint extra;
	}

	private struct INPUT
	{
		public uint type;

		public Union u;
	}

	[StructLayout(LayoutKind.Explicit)]
	private struct Union
	{
		[FieldOffset(0)]
		public MI mi;

		[FieldOffset(0)]
		public KI ki;
	}

	private struct MI
	{
		public int x;

		public int y;

		public uint data;

		public uint flags;

		public uint time;

		public nuint extra;
	}

	private struct KI
	{
		public ushort vk;

		public ushort scan;

		public uint flags;

		public uint time;

		public nuint extra;
	}

	private readonly DispatcherTimer timer = new DispatcherTimer((DispatcherPriority)5)
	{
		Interval = TimeSpan.FromMilliseconds(15L)
	};

	private readonly Dictionary<int, Macro> map = new Dictionary<int, Macro>();

	private readonly Dictionary<int, Run> runs = new Dictionary<int, Run>();

	private readonly HashSet<int> suppressed = new HashSet<int>();

	private readonly Dictionary<int, int> held = new Dictionary<int, int>();

	private readonly HookProc keyboard;

	private readonly HookProc mouse;

	private nint kh;

	private nint mh;

	private nint runningWindow;

	private bool disposed;

	private readonly HashSet<int> diagnosed = new HashSet<int>();

	public Func<int, bool>? Capture;

	private AnchorMonitor? anchor;

	private readonly HashSet<int> awaitRelease = new HashSet<int>();

	private bool measureTiming;

	private long lastTickStamp;

	private int tickSamples;

	private double tickSumMs;

	private double tickMaxMs;

	private int pendingDiagnostics;

	private readonly HashSet<int> changing = new HashSet<int>();

	private bool releasingAll;

	private bool disposePending;

	private long stopRevision;

	public bool Active { get; private set; }

	public int ToggleKey { get; }

	public event Action? Emergency;

	public event Action? ToggleRequested;

	public event Action<string>? Error;

	public event Action<string>? Diagnostic;

	internal void SetAnchor(AnchorRules? rules)
	{
		if (Active && rules != null)
		{
			anchor = new AnchorMonitor(rules);
		}
	}

	private void ResetTiming()
	{
		lastTickStamp = 0L;
		tickSamples = 0;
		tickSumMs = 0.0;
		tickMaxMs = 0.0;
	}

	private DispatcherOperation? QueueLog(string level, string message)
	{
		if (pendingDiagnostics >= 32)
		{
			return null;
		}
		pendingDiagnostics++;
		return timer.Dispatcher.BeginInvoke((DispatcherPriority)4, (Delegate)(Action)(() =>
		{
			pendingDiagnostics--;
			DiagnosticsLog.Write(level, message);
		}));
	}

	[Conditional("OVERTIME_DESKTOP_QA")]
	private void QaStarted()
	{
	}

	[Conditional("OVERTIME_DESKTOP_QA")]
	private void QaFinished(string reason)
	{
	}

	[Conditional("OVERTIME_DESKTOP_QA")]
	private void QaCleared()
	{
	}

	[Conditional("OVERTIME_DESKTOP_QA")]
	private void QaReport(string reason)
	{
	}

	private void ReportTiming()
	{
		if (tickSamples > 0)
		{
			QueueLog("PERF", FormattableString.Invariant($"Desktop scheduler / RequestedInterval_ms={15} | Samples={tickSamples} | MeanInterval_ms={tickSumMs / (double)tickSamples:F2} | MaxInterval_ms={tickMaxMs:F2}"));
		}
		ResetTiming();
	}

	private void ObserveTiming()
	{
		if (!measureTiming)
		{
			return;
		}
		long timestamp = Stopwatch.GetTimestamp();
		if (lastTickStamp != 0L)
		{
			double totalMilliseconds = Stopwatch.GetElapsedTime(lastTickStamp, timestamp).TotalMilliseconds;
			tickSamples++;
			tickSumMs += totalMilliseconds;
			tickMaxMs = Math.Max(tickMaxMs, totalMilliseconds);
			if (tickSamples >= 128)
			{
				ReportTiming();
			}
		}
		lastTickStamp = timestamp;
	}

	public InputEngine()
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Expected Obj, but got Unknown
		short num = VkKeyScanEx('\\', GetKeyboardLayout(0u));
		ToggleKey = ((num >= 0 && num >> 8 == 0) ? (num & 0xFF) : 220);
		keyboard = Keyboard;
		mouse = Mouse;
		timer.Tick += Tick;
		nint moduleHandle = GetModuleHandle(null);
		kh = SetWindowsHookEx(13, keyboard, moduleHandle, 0u);
		mh = SetWindowsHookEx(14, mouse, moduleHandle, 0u);
		if (kh == IntPtr.Zero || mh == IntPtr.Zero)
		{
			Dispose();
			throw new InvalidOperationException("Could not register input hooks.");
		}
	}

	public void Start(IEnumerable<Macro> macros)
	{
		if (disposed)
		{
			throw new ObjectDisposedException("InputEngine");
		}
		if (releasingAll || changing.Count != 0)
		{
			throw new InvalidOperationException("Output cleanup is still in progress.");
		}
		long num = stopRevision + 1;
		Stop();
		if (disposed || stopRevision != num)
		{
			return;
		}
		if (held.Count != 0)
		{
			throw new InvalidOperationException("Previous output release could not be confirmed. Engine remains off. Release physical keys and retry manually.");
		}
		diagnosed.Clear();
		Dictionary<int, Macro> dictionary = new Dictionary<int, Macro>();
		foreach (Macro item in macros.Where((Macro x) => x.Enabled))
		{
			if (item.Bind <= 0 || item.Bind > 254 || item.Bind == 117 || item.Bind == ToggleKey || item.Actions.Length == 0 || item.Actions.Any((int k) => k <= 0 || k > 254 || k == 117) || !new ReadOnlySpan<string>(new string[3] { "repeat", "hold", "burst" }).Contains(item.Kind) || (item.Kind == "hold" && item.Actions.Length != 1) || (item.IsBasicRepeat && (item.Delay < 20 || item.Delay > 5000)))
			{
				throw new InvalidOperationException("Invalid bind, delay or action: " + item.Name);
			}
			if (!dictionary.TryAdd(item.Bind, item.Copy()))
			{
				throw new InvalidOperationException("Duplicate bind: " + KeyName(item.Bind));
			}
		}
		if (dictionary.Count == 0)
		{
			throw new InvalidOperationException("Enable at least one action.");
		}
		if (disposed || stopRevision != num)
		{
			return;
		}
		foreach (KeyValuePair<int, Macro> item2 in dictionary)
		{
			map.Add(item2.Key, item2.Value);
		}
		Active = true;
	}

	public void Stop()
	{
		Stop("stop");
	}

	private void Stop(string reason)
	{
		stopRevision++;
		Active = false;
		try
		{
			Clear(reason);
		}
		finally
		{
			anchor?.Dispose();
			anchor = null;
			map.Clear();
		}
	}

	internal static (nint Window, bool PassThrough) TestTarget()
	{
		try
		{
			nint foregroundWindow = GetForegroundWindow();
			if (foregroundWindow == IntPtr.Zero)
			{
				return (Window: IntPtr.Zero, PassThrough: false);
			}
			GetWindowThreadProcessId(foregroundWindow, out var pid);
			if (pid == 0)
			{
				return (Window: IntPtr.Zero, PassThrough: false);
			}
			using Process process = Process.GetProcessById((int)pid);
			string processName = process.ProcessName;
			if (processName.Equals("notepad", StringComparison.OrdinalIgnoreCase))
			{
				return (Window: foregroundWindow, PassThrough: false);
			}
			if (!BuildFlavor.DesktopQA && (processName.Equals("RobloxPlayerBeta", StringComparison.OrdinalIgnoreCase) || processName.Equals("RobloxStudioBeta", StringComparison.OrdinalIgnoreCase)))
			{
				return (Window: foregroundWindow, PassThrough: true);
			}
			return (Window: IntPtr.Zero, PassThrough: false);
		}
		catch
		{
			return (Window: IntPtr.Zero, PassThrough: false);
		}
	}

	private void Clear(string reason = "cleanup")
	{
		if (releasingAll)
		{
			return;
		}
		releasingAll = true;
		try
		{
			timer.Stop();
			ReportTiming();
			measureTiming = false;
			runningWindow = IntPtr.Zero;
			if (anchor != null)
			{
				foreach (int key2 in runs.Keys)
				{
					if (anchor.Includes(key2))
					{
						awaitRelease.Add(key2);
					}
				}
			}
			int[] array = held.Keys.ToArray();
			runs.Clear();
			held.Clear();
			int[] array2 = array;
			foreach (int key in array2)
			{
				try
				{
					Transition(key, null);
				}
				catch (Exception ex)
				{
					Active = false;
					Error?.Invoke("Release failed: " + ex.Message);
				}
			}
		}
		finally
		{
			releasingAll = false;
			CompletePendingDispose();
		}
	}

	private nint Keyboard(int code, nint w, nint l)
	{
		if (code >= 0)
		{
			KData kData = Marshal.PtrToStructure<KData>(l);
			int num = ((IntPtr)w).ToInt32();
			bool flag = (kData.flags & 0x10) == 0;
			if (flag)
			{
				bool flag2 = (((uint)(num - 256) <= 1u || (uint)(num - 260) <= 1u) ? true : false);
				flag = flag2;
			}
			bool flag3 = flag;
			if (flag3)
			{
				int vk = (int)kData.vk;
				bool flag2 = ((num == 256 || num == 260) ? true : false);
				flag3 = Handle(vk, flag2);
			}
			if (flag3)
			{
				return 1;
			}
		}
		return CallNextHookEx(kh, code, w, l);
	}

	private nint Mouse(int code, nint w, nint l)
	{
		if (code >= 0)
		{
			int num = ((IntPtr)w).ToInt32();
			bool flag;
			switch (num)
			{
			case 513:
			case 514:
			case 516:
			case 517:
			case 519:
			case 520:
			case 523:
			case 524:
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (flag)
			{
				MData mData = Marshal.PtrToStructure<MData>(l);
				int num2;
				switch (num)
				{
				case 513:
				case 514:
					num2 = 1;
					break;
				case 516:
				case 517:
					num2 = 2;
					break;
				case 519:
				case 520:
					num2 = 4;
					break;
				default:
					num2 = ((mData.data >> 16 == 1) ? 5 : 6);
					break;
				}
				int num3 = num2;
				flag = (mData.flags & 1) == 0;
				if (flag)
				{
					num2 = num3;
					bool down;
					switch (num)
					{
					case 513:
					case 516:
					case 519:
					case 523:
						down = true;
						break;
					default:
						down = false;
						break;
					}
					flag = Handle(num2, down);
				}
				if (flag)
				{
					return 1;
				}
			}
		}
		return CallNextHookEx(mh, code, w, l);
	}

	private bool Handle(int key, bool down)
	{
		try
		{
			if (disposed)
			{
				return false;
			}
			if (!down)
			{
				awaitRelease.Remove(key);
				bool result = suppressed.Remove(key);
				if (runs.TryGetValue(key, out Run value) && value.M.Kind != "burst")
				{
					if (value.M.Kind == "hold")
					{
						Finish(key);
					}
					else if (value.M.IsBasicRepeat)
					{
						Finish(key);
					}
					else
					{
						Finish(key);
					}
				}
				return result;
			}
			if (suppressed.Contains(key))
			{
				return true;
			}
			if (awaitRelease.Contains(key))
			{
				return false;
			}
			if (key == 117)
			{
				if (Active || Capture != null)
				{
					suppressed.Add(key);
					Stop("emergency");
					Emergency?.Invoke();
					return true;
				}
				return false;
			}
			if (releasingAll)
			{
				return false;
			}
			if (key == ToggleKey)
			{
				suppressed.Add(key);
				ToggleRequested?.Invoke();
				return true;
			}
			Func<int, bool>? capture = Capture;
			if (capture != null && capture(key))
			{
				suppressed.Add(key);
				return true;
			}
			if (!Active || !map.TryGetValue(key, out Macro value2))
			{
				return false;
			}
			(nint, bool) tuple = TestTarget();
			if (tuple.Item1 == IntPtr.Zero)
			{
				if (runs.Count > 0)
				{
					Clear("foreground-unavailable");
				}
				return false;
			}
			if (runs.Count > 0 && runningWindow != tuple.Item1)
			{
				Clear("foreground-changed");
			}
			if (!Active || awaitRelease.Contains(key) || map.GetValueOrDefault(key) != value2)
			{
				return false;
			}
			bool observedAnchor = false;
			if (anchor != null && anchor.Includes(key))
			{
				AnchorReading anchorReading = anchor.Reading(tuple.Item1);
				observedAnchor = anchorReading != AnchorReading.Unavailable;
				if (anchorReading == AnchorReading.Present)
				{
					awaitRelease.Add(key);
					if (runs.ContainsKey(key))
					{
						Finish(key, "policy");
					}
					return false;
				}
			}
			(runningWindow, _) = tuple;
			if (runs.Count == 0)
			{
				ResetTiming();
				measureTiming = !tuple.Item2;
			}
			if (!tuple.Item2)
			{
				suppressed.Add(key);
			}
			if (runs.TryGetValue(key, out Run value3))
			{
				if (value3.M.IsBasicRepeat)
				{
					value3.Released = false;
				}
				return !tuple.Item2;
			}
			Run run = new Run(value2)
			{
				ObservedAnchor = observedAnchor,
				Due = Environment.TickCount64,
				Report = diagnosed.Add(key)
			};
			runs.Add(key, run);
			if (run.Report)
			{
				Diagnostic?.Invoke("DIAG: " + value2.Name + " / physical bind detected; waiting for hybrid output.");
			}
			if (!Current(key, run))
			{
				return !tuple.Item2;
			}
			if (value2.Kind == "hold")
			{
				Claim(run, value2.Actions[0], hold: true);
				if (Current(key, run) && run.Report)
				{
					Diagnostic?.Invoke("DIAG: " + value2.Name + " / hold requested; output receipt unverified.");
				}
			}
			else if (value2.IsBasicRepeat && !held.ContainsKey(value2.Actions[0]))
			{
				Claim(run, value2.Actions[0]);
				if (!Current(key, run))
				{
					return !tuple.Item2;
				}
				run.Started = true;
				run.Index = 1;
				run.ReleaseDue = Environment.TickCount64 + 15;
				if (run.Report)
				{
					Diagnostic?.Invoke("DIAG: " + value2.Name + " / four-tap holding cycle started; receipt unverified.");
				}
			}
			if (Current(key, run))
			{
				timer.Start();
			}
			return !tuple.Item2;
		}
		catch (Exception ex)
		{
			Stop("exception");
			Error?.Invoke(ex.Message);
			return false;
		}
	}

	private bool Current(int bind, Run run)
	{
		if (Active && !disposed && runs.TryGetValue(bind, out Run value))
		{
			return value == run;
		}
		return false;
	}

	private void Claim(Run run, int key, bool hold = false)
	{
		if (hold)
		{
			run.Held = true;
		}
		else
		{
			run.Pulse = key;
		}
		int valueOrDefault = held.GetValueOrDefault(key);
		held[key] = valueOrDefault + 1;
		if (valueOrDefault == 0)
		{
			Transition(key, run);
		}
	}

	private void ReleaseOutput(int key)
	{
		if (held.TryGetValue(key, out var value))
		{
			if (value > 1)
			{
				held[key] = value - 1;
				return;
			}
			held.Remove(key);
			Transition(key, null);
		}
	}

	private void Transition(int key, Run? press)
	{
		if (!changing.Add(key))
		{
			return;
		}
		try
		{
			bool flag = press != null;
			while (true)
			{
				bool flag2;
				try
				{
					flag2 = ((press != null) ? Press(press, key) : Send(key, flag));
				}
				catch
				{
					held.TryAdd(key, 1);
					throw;
				}
				if (!flag2)
				{
					if (flag)
					{
						held.Remove(key);
					}
					else
					{
						held.TryAdd(key, 1);
					}
					throw new InvalidOperationException(flag ? "Output call failed." : "Windows rejected an output release.");
				}
				if (held.ContainsKey(key) == flag)
				{
					break;
				}
				if (!flag)
				{
					if (!Active || disposed || runningWindow == IntPtr.Zero || TestTarget().Window != runningWindow)
					{
						held.Remove(key);
						Clear("foreground-changed");
						break;
					}
					if (!held.ContainsKey(key))
					{
						break;
					}
				}
				press = null;
				flag = !flag;
			}
		}
		finally
		{
			changing.Remove(key);
			CompletePendingDispose();
		}
	}

	private void Finish(int key, string reason = "release")
	{
		if (runs.Remove(key, out Run value))
		{
			if (value.Held)
			{
				ReleaseOutput(value.M.Actions[0]);
			}
			if (value.Pulse != 0)
			{
				ReleaseOutput(value.Pulse);
			}
		}
		if (runs.Count == 0)
		{
			timer.Stop();
			ReportTiming();
			measureTiming = false;
		}
	}

	private void Tick(object? sender, EventArgs e)
	{
		try
		{
			if (disposed || releasingAll || changing.Count != 0)
			{
				return;
			}
			if (!Active || runningWindow == IntPtr.Zero || TestTarget().Window != runningWindow)
			{
				if (runs.Count > 0)
				{
					QueueLog("INFO", "Active actions cleared because the allowed foreground window changed or became unavailable.");
				}
				Clear("foreground-or-inactive");
				return;
			}
			ObserveTiming();
			long tickCount = Environment.TickCount64;
			int[] array = runs.Keys.ToArray();
			foreach (int num in array)
			{
				if (!runs.TryGetValue(num, out Run value))
				{
					continue;
				}
				if (anchor != null && anchor.Includes(num))
				{
					AnchorReading anchorReading = anchor.Reading(runningWindow);
					if (anchorReading == AnchorReading.Present || (anchorReading == AnchorReading.Unavailable && value.ObservedAnchor))
					{
						awaitRelease.Add(num);
						Finish(num, "policy");
						continue;
					}
					value.ObservedAnchor = anchorReading != AnchorReading.Unavailable;
				}
				if (value.Held)
				{
					continue;
				}
				if (value.Pulse != 0)
				{
					if (tickCount < value.ReleaseDue)
					{
						continue;
					}
					int pulse = value.Pulse;
					value.Pulse = 0;
					ReleaseOutput(pulse);
					if (!Current(num, value))
					{
						continue;
					}
					if (value.Released || (value.M.Kind == "burst" && value.Index == value.M.Actions.Length))
					{
						Finish(num, value.Released ? "release" : "completed");
					}
					else if (value.M.IsBasicRepeat)
					{
						value.Index = 0;
						value.BasicTaps++;
						bool flag = value.BasicTaps == 4;
						if (flag)
						{
							value.BasicTaps = 0;
						}
						value.Due = tickCount + (flag ? Math.Max(15, value.M.EffectiveDelay) : 15);
					}
					else
					{
						int val = value.M.WaitAfterAt(value.Index - 1);
						if (value.Index == value.M.Actions.Length)
						{
							value.Index = 0;
						}
						value.Due = Math.Max(value.Due, tickCount + Math.Max(15, val));
					}
				}
				else if (value.Released && value.Started)
				{
					Finish(num);
				}
				else
				{
					if (tickCount < value.Due)
					{
						continue;
					}
					int key = value.M.Actions[value.Index];
					if (held.ContainsKey(key))
					{
						value.Due = tickCount + 15;
						continue;
					}
					Claim(value, key);
					if (Current(num, value))
					{
						if (value.Report && !value.Started)
						{
							Diagnostic?.Invoke("DIAG: " + value.M.Name + " / output call completed; receipt unverified.");
						}
						if (Current(num, value))
						{
							value.Started = true;
							value.ReleaseDue = tickCount + 15;
							value.Due = tickCount + value.M.EffectiveDelay;
							value.Index++;
						}
					}
				}
			}
		}
		catch (Exception ex)
		{
			Stop("exception");
			Error?.Invoke(ex.Message);
		}
	}

	public static string KeyName(int k)
	{
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		return k switch
		{
			0 => "Set bind", 
			1 => "LButton", 
			2 => "RButton", 
			4 => "MButton", 
			5 => "XButton1", 
			6 => "XButton2", 
			160 => "LShift", 
			161 => "RShift", 
			162 => "LCtrl", 
			163 => "RCtrl", 
			164 => "LAlt", 
			165 => "RAlt", 
			_ => ((object)KeyInterop.KeyFromVirtualKey(k)/*cast due to constrained. prefix*/).ToString(), 
		};
	}

	private bool Press(Run run, int key)
	{
		return Send(key, down: true);
	}

	private bool Send(int key, bool down)
	{
		return SendCore(key, down);
	}

	private static bool SendCore(int key, bool down)
	{
		if (((uint)(key - 1) > 1u && (uint)(key - 4) > 2u) || 1 == 0)
		{
			CSInputs.SendInput.Keyboard.Send((KeyboardKeys)(ushort)key, down ? KeyFlags.KeyDown : KeyFlags.KeyUp);
			return true;
		}
		INPUT iNPUT = new INPUT
		{
			type = 0u,
			u = 
			{
				mi = 
				{
					flags = key switch
					{
						1 => down ? 2u : 4u, 
						2 => down ? 8u : 16u, 
						4 => down ? 32u : 64u, 
						_ => down ? 128u : 256u, 
					},
					data = key switch
					{
						6 => 2u, 
						5 => 1u, 
						_ => 0u, 
					}
				}
			}
		};
		return SendInput(1u, new INPUT[1] { iNPUT }, Marshal.SizeOf<INPUT>()) == 1;
	}

	public void Dispose()
	{
		if (disposed)
		{
			return;
		}
		disposed = true;
		try
		{
			Stop();
		}
		finally
		{
			disposePending = true;
			CompletePendingDispose();
		}
	}

	private void CompletePendingDispose()
	{
		if (!disposePending || releasingAll || changing.Count != 0)
		{
			return;
		}
		disposePending = false;
		try
		{
			if (held.Count != 0)
			{
				Clear();
			}
		}
		finally
		{
			if (kh != IntPtr.Zero)
			{
				UnhookWindowsHookEx(kh);
			}
			if (mh != IntPtr.Zero)
			{
				UnhookWindowsHookEx(mh);
			}
		}
	}

	[DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern nint SetWindowsHookEx(int id, HookProc f, nint mod, uint thread);

	[DllImport("user32.dll")]
	private static extern bool UnhookWindowsHookEx(nint hook);

	[DllImport("user32.dll")]
	private static extern nint CallNextHookEx(nint hook, int code, nint w, nint l);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	private static extern nint GetModuleHandle(string? name);

	[DllImport("user32.dll")]
	private static extern uint SendInput(uint n, INPUT[] i, int size);

	[DllImport("user32.dll")]
	private static extern nint GetForegroundWindow();

	[DllImport("user32.dll")]
	private static extern uint GetWindowThreadProcessId(nint h, out uint pid);

	[DllImport("user32.dll")]
	private static extern nint GetKeyboardLayout(uint thread);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern short VkKeyScanEx(char ch, nint layout);
}
