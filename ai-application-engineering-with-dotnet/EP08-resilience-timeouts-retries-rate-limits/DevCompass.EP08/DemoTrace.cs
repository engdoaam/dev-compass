namespace DevCompass.EP08;

// Single-operation diagnostic record for this isolated synthetic demo only.
public sealed record AttemptEvent(int Number, TimeSpan At, string Method,
    string Uri, string Json);
public sealed record RetryEvent(int Attempt, TimeSpan Delay, TimeSpan At);

public sealed class DemoTrace(TimeProvider clock)
{
    private readonly long start = clock.GetTimestamp();
    private readonly object gate = new();
    private readonly List<AttemptEvent> attempts = [];
    private readonly List<RetryEvent> retries = [];
    private int totalBudgetExpired;

    public TaskCompletionSource FirstAttemptStarted { get; } =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource FirstRetryScheduled { get; } =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public IReadOnlyList<AttemptEvent> Attempts
    {
        get { lock (gate) return attempts.ToArray(); }
    }
    public IReadOnlyList<RetryEvent> Retries
    {
        get { lock (gate) return retries.ToArray(); }
    }
    public bool TotalBudgetExpired => Volatile.Read(ref totalBudgetExpired) != 0;
    public void MarkTotalBudgetExpired() => Interlocked.Exchange(ref totalBudgetExpired, 1);

    public int RecordAttempt(HttpRequestMessage request, string json)
    {
        int number;
        lock (gate)
        {
            number = attempts.Count + 1;
            attempts.Add(new(number, clock.GetElapsedTime(start),
                request.Method.Method, request.RequestUri!.AbsoluteUri, json));
        }
        FirstAttemptStarted.TrySetResult();
        return number;
    }

    public void RecordRetry(int attempt, TimeSpan delay)
    {
        lock (gate)
            retries.Add(new(attempt, delay, clock.GetElapsedTime(start)));
        FirstRetryScheduled.TrySetResult();
    }
}
