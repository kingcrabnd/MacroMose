using System.Diagnostics;
using MacroMose.App.Core.Abstractions;

namespace MacroMose.App.Core.Timing;

/// <summary>
/// High-precision waiter combining coarse sleep with short spin-wait to achieve sub-millisecond
/// responsiveness and accurate delays while immediately honoring cancellation.
/// </summary>
public sealed class PrecisionTimeProvider : ITimeProvider
{
    private const double SleepThresholdMs = 15.0;
    private const double SleepGuardMs = 8.0;

    public long GetTimestamp() => Stopwatch.GetTimestamp();

    public long TimestampFrequency => Stopwatch.Frequency;

    public double GetElapsedMilliseconds(long startTimestamp, long endTimestamp) =>
        (endTimestamp - startTimestamp) * 1000.0 / Stopwatch.Frequency;

    public void WaitMilliseconds(double milliseconds, CancellationToken cancellationToken)
    {
        if (milliseconds <= 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return;
        }

        long start = Stopwatch.GetTimestamp();
        long targetTicks = (long)(milliseconds * Stopwatch.Frequency / 1000.0);
        long deadline = start + targetTicks;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            long remainingTicks = deadline - Stopwatch.GetTimestamp();
            if (remainingTicks <= 0)
            {
                return;
            }

            double remainingMs = remainingTicks * 1000.0 / Stopwatch.Frequency;
            if (remainingMs > SleepThresholdMs)
            {
                int sleepMs = (int)Math.Min(Math.Max(1.0, remainingMs - SleepGuardMs), 10.0);
                if (cancellationToken.WaitHandle.WaitOne(sleepMs))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                }
            }
            else if (remainingMs > 2.0)
            {
                Thread.Yield();
            }
            else
            {
                Thread.SpinWait(64);
            }
        }
    }
}
