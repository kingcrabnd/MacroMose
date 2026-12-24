namespace MacroMose.App.Core.Abstractions;

/// <summary>
/// Abstraction over high-resolution monotonic timing to keep Recorder and Player unit-testable.
/// </summary>
public interface ITimeProvider
{
    long GetTimestamp();

    long TimestampFrequency { get; }

    double GetElapsedMilliseconds(long startTimestamp, long endTimestamp);

    void WaitMilliseconds(double milliseconds, CancellationToken cancellationToken);
}
