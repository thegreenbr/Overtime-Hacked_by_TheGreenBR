using System;
using System.Diagnostics;
using System.Threading;
using Overtime.Engine;

namespace Overtime;

internal sealed class AnchorMonitor : IDisposable
{
	private sealed record Observation(nint Window, AnchorReading Reading, long Stamp);

	private readonly Timer timer;

	private readonly AnchorRules rules;

	private Observation? last;

	private int busy;

	private int disposed;

	internal AnchorMonitor(AnchorRules rules)
	{
		this.rules = rules;
		timer = new Timer(Poll, null, 0, 75);
	}

	private void Poll(object? state)
	{
		if (Interlocked.Exchange(ref busy, 1) != 0)
		{
			return;
		}
		try
		{
			if (Volatile.Read(in disposed) == 0)
			{
				long timestamp = Stopwatch.GetTimestamp();
				nint item = InputEngine.TestTarget().Window;
				AnchorReading reading = ((item != 0) ? AnchorPixels.Read(item, rules.Template).Reading : AnchorReading.Unavailable);
				Volatile.Write(ref last, new Observation(item, reading, timestamp));
			}
		}
		catch (Exception ex) when (!(ex is OutOfMemoryException))
		{
			Volatile.Write(ref last, null);
		}
		finally
		{
			Volatile.Write(ref busy, 0);
		}
	}

	internal bool Includes(int bind)
	{
		return rules.Includes(bind);
	}

	internal AnchorReading Reading(nint window)
	{
		Observation observation = Volatile.Read(in last);
		if (!(observation != null) || observation.Window != window || !(Stopwatch.GetElapsedTime(observation.Stamp).TotalMilliseconds < 225.0))
		{
			return AnchorReading.Unavailable;
		}
		return observation.Reading;
	}

	public void Dispose()
	{
		Volatile.Write(ref disposed, 1);
		timer.Dispose();
	}
}
