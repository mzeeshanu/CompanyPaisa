namespace CompanyPaisa.Core.Services;

/// <summary>
/// Small retry-with-delays helper shared by background startup jobs (<c>AnalyticsImport</c>, <c>EdgeCachePurgeOnStart</c>).
/// Cancellation (<see cref="OperationCanceledException"/>) propagates immediately without retrying.
/// </summary>
public static class Retry
{
    /// <summary>
    /// Runs <paramref name="action"/> and retries on non-cancellation exceptions after each delay in <paramref name="delays"/>.
    /// Returns <see langword="true"/> when <paramref name="action"/> succeeds, or <see langword="false"/> after invoking
    /// <paramref name="onGiveUp"/> once retries are exhausted.
    /// </summary>
    public static async Task<bool> RunAsync(
        Func<CancellationToken, Task> action,
        IReadOnlyList<TimeSpan> delays,
        Action<Exception> onRetry,
        Action<Exception> onGiveUp,
        CancellationToken ct)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                await action(ct);
                return true;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                if (attempt >= delays.Count)
                {
                    onGiveUp(ex);
                    return false;
                }
                onRetry(ex);
                await Task.Delay(delays[attempt], ct);
            }
        }
    }
}
