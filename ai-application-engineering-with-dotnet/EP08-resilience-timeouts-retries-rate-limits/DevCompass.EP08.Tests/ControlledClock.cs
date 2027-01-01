using System.Threading.Channels;
using Microsoft.Extensions.Time.Testing;

namespace DevCompass.EP08.Tests;

// Real Polly timers use this fake clock. A test advances only after a timer is
// scheduled; the real-time watchdog detects a hung test, not simulated delays.
internal sealed class ControlledClock : TimeProvider
{
    private readonly FakeTimeProvider fake =
        new(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
    private readonly Channel<TimeSpan> scheduled = Channel.CreateUnbounded<TimeSpan>();

    public override DateTimeOffset GetUtcNow() => fake.GetUtcNow();
    public override long GetTimestamp() => fake.GetTimestamp();
    public override long TimestampFrequency => fake.TimestampFrequency;
    public void Advance(TimeSpan duration) => fake.Advance(duration);

    public override ITimer CreateTimer(TimerCallback callback, object? state,
        TimeSpan dueTime, TimeSpan period)
    {
        var timer = fake.CreateTimer(callback, state, dueTime, period);
        Note(dueTime);
        return new ObservedTimer(timer, Note);
    }

    private void Note(TimeSpan due)
    {
        if (due != Timeout.InfiniteTimeSpan)
            scheduled.Writer.TryWrite(due);
    }

    public async Task WaitForTimerAsync(TimeSpan expected)
    {
        using var watchdog = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (await scheduled.Reader.WaitToReadAsync(watchdog.Token))
        {
            while (scheduled.Reader.TryRead(out var delay))
                if (delay == expected)
                    return;
        }
        throw new InvalidOperationException("Expected timer was never scheduled.");
    }

    public async Task AdvanceTimerAsync(TimeSpan duration)
    {
        if (duration == TimeSpan.Zero)
            return;
        await WaitForTimerAsync(duration);
        Advance(duration);
    }

    private sealed class ObservedTimer(ITimer inner, Action<TimeSpan> note) : ITimer
    {
        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            bool changed = inner.Change(dueTime, period);
            if (changed) note(dueTime);
            return changed;
        }
        public void Dispose() => inner.Dispose();
        public ValueTask DisposeAsync() => inner.DisposeAsync();
    }
}
