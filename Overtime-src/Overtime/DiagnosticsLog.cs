using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;

namespace Overtime;

internal static class DiagnosticsLog
{
	private static readonly object Gate = new object();

	private static readonly string Folder = Path.Combine(BuildFlavor.DataRoot, "logs");

	private static readonly string LogPath = Path.Combine(Folder, "overtime.log");

	private const long MaxBytes = 1048576L;

	private static Timer? sampler;

	private static TimeSpan previousCpu;

	private static long previousTick;

	private static bool running;

	private static string session = "";

	private static long startedTick;

	private static int samples;

	public static void Start()
	{
		lock (Gate)
		{
			if (running)
			{
				return;
			}
			running = true;
			session = Guid.NewGuid().ToString("N").Substring(0, 8);
			startedTick = Stopwatch.GetTimestamp();
			samples = 0;
			Write("INFO", (BuildFlavor.DesktopQA ? "Overtime Desktop QA 1.0.0 — Closed Beta" : "Overtime 1.0.0 — Closed Beta") + " starting / .NET " + Environment.Version?.ToString() + " / " + Environment.OSVersion.Version);
			try
			{
				using Process process = Process.GetCurrentProcess();
				previousCpu = process.TotalProcessorTime;
				previousTick = Stopwatch.GetTimestamp();
				sampler = new Timer(Sample, null, TimeSpan.FromSeconds(10L), TimeSpan.FromSeconds(60L));
			}
			catch (Exception ex)
			{
				Error("Start performance monitor", ex);
			}
		}
	}

	private static void Sample(object? state)
	{
		lock (Gate)
		{
			if (!running)
			{
				return;
			}
			try
			{
				using Process process = Process.GetCurrentProcess();
				long timestamp = Stopwatch.GetTimestamp();
				TimeSpan totalProcessorTime = process.TotalProcessorTime;
				double totalMilliseconds = Stopwatch.GetElapsedTime(previousTick, timestamp).TotalMilliseconds;
				if (!(totalMilliseconds <= 0.0))
				{
					double num = Math.Clamp((totalProcessorTime - previousCpu).TotalMilliseconds / totalMilliseconds / (double)Environment.ProcessorCount * 100.0, 0.0, 100.0);
					previousCpu = totalProcessorTime;
					previousTick = timestamp;
					samples++;
					Write("PERF", FormattableString.Invariant($"Uptime_s={Stopwatch.GetElapsedTime(startedTick, timestamp).TotalSeconds:F1} | CPU_total={num:F2}% | WorkingSet={(double)process.WorkingSet64 / 1048576.0:F1} MiB | Private={(double)process.PrivateMemorySize64 / 1048576.0:F1} MiB | Managed={(double)GC.GetTotalMemory(forceFullCollection: false) / 1048576.0:F1} MiB | Gen2={GC.CollectionCount(2)} | PeakWorkingSet={(double)process.PeakWorkingSet64 / 1048576.0:F1} MiB"));
				}
			}
			catch (Exception ex)
			{
				Error("Sample performance", ex);
			}
		}
	}

	public static void Stop()
	{
		lock (Gate)
		{
			if (running)
			{
				sampler?.Dispose();
				sampler = null;
				Sample(null);
				running = false;
				Write("INFO", FormattableString.Invariant($"Overtime shutting down | Uptime_s={Stopwatch.GetElapsedTime(startedTick).TotalSeconds:F1} | Samples={samples}"));
			}
		}
	}

	public static void Error(string context, Exception ex)
	{
		Write("ERROR", context + ": " + ex);
	}

	public static void Write(string level, string message)
	{
		lock (Gate)
		{
			try
			{
				Directory.CreateDirectory(Folder);
				if (File.Exists(LogPath) && new FileInfo(LogPath).Length >= 1048576)
				{
					File.Move(LogPath, LogPath + ".1", overwrite: true);
				}
				string text = message.Replace("\r", " ").Replace("\n", " | ");
				if (text.Length > 8192)
				{
					text = text.Substring(0, 8192);
				}
				File.AppendAllText(LogPath, $"{DateTimeOffset.Now.ToString("O", CultureInfo.InvariantCulture)} [{level}] [session={session}] {text}{Environment.NewLine}");
			}
			catch
			{
			}
		}
	}
}
