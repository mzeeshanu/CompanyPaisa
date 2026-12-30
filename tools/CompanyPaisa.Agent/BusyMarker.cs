namespace CompanyPaisa.Agent;

/// <summary>
/// A file held open while a job runs, so setup never stops the worker in the middle of one. Windows removes it when the
/// process ends, however it ends; a leftover after a power cut can be deleted, so it doesn't count.
/// </summary>
public sealed class BusyMarker(string path)
{
    public const string FileName = "job-running";

    private readonly Lock _gate = new();
    private FileStream? _file;
    private int _jobs;

    public static BusyMarker Beside(string agentDb) => new(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(agentDb))!, FileName));

    /// <summary>Dispose the answer when the job has ended.</summary>
    public IDisposable Job()
    {
        lock (_gate)
        {
            if (_jobs++ == 0)
            {
                // Not being able to mark it must not stop the job.
                try { _file = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
        }
        return new End(this);
    }

    /// <summary>Whether a worker on this PC is running a job now.</summary>
    public bool IsBusy()
    {
        if (!File.Exists(path)) return false;
        try
        {
            using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
            File.Delete(path);
            return false;
        }
        catch (FileNotFoundException) { return false; }
        catch (IOException) { return true; }
    }

    private void Ended()
    {
        lock (_gate)
        {
            if (--_jobs > 0) return;
            _file?.Dispose();
            _file = null;
        }
    }

    private sealed class End(BusyMarker marker) : IDisposable
    {
        private int _done;
        public void Dispose() { if (Interlocked.Exchange(ref _done, 1) == 0) marker.Ended(); }
    }
}
