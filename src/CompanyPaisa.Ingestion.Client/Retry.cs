namespace CompanyPaisa.Ingestion.Client;

/// <summary>Asks again when the server can't be reached or is busy.</summary>
internal static class Retry
{
    public static async Task<T> RunAsync<T>(Func<Task<T>> call, IReadOnlyList<TimeSpan> waits, Action<string> log, CancellationToken ct)
    {
        for (var attempt = 0; ; attempt++)
        {
            try { return await call(); }
            catch (Exception ex) when (attempt < waits.Count && !ct.IsCancellationRequested && MayPass(ex))
            {
                log($"{ex.Message} Trying again in {waits[attempt].TotalSeconds:N0} seconds.");
                await Task.Delay(waits[attempt], ct);
            }
        }
    }

    /// <summary>No connection, a timeout, a busy server or a fault there. A refusal, or a key that isn't accepted, won't change by asking again.</summary>
    private static bool MayPass(Exception ex) => ex switch
    {
        HttpRequestException { StatusCode: null } or IOException or TaskCanceledException => true,
        HttpRequestException { StatusCode: { } status } => (int)status is >= 500 or 408 or 429,
        _ => false
    };
}
