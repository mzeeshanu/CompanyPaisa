using System.Buffers;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CompanyPaisa.Ingestion;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Api.Ops;

/// <summary>
/// <c>/ops/ingest/v1</c>: how a worker gets the current data set and sends back what a job changed (ADR 0003). Same host
/// gate and signed requests as the agent's other calls. The addresses only exist when Ingestion:Enabled is true.
/// </summary>
public static class IngestionEndpoints
{
    /// <summary>Calls a minute from one address, counted before anything is checked, so guessing keys is slow too.</summary>
    public const string RateLimitPolicy = "ingestion";

    /// <summary>A run can't be for a later time than now; a little for clocks that differ.</summary>
    private static readonly TimeSpan ClockSlack = TimeSpan.FromMinutes(10);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly string NoBody = Convert.ToHexStringLower(SHA256.HashData([]));

    public static void MapCompanyPaisaIngestion(this WebApplication app)
    {
        if (!app.Services.GetRequiredService<IOptions<IngestionOptions>>().Value.Enabled) return;
        var group = app.MapGroup(IngestionProtocol.Root).ExcludeFromDescription().RequireRateLimiting(RateLimitPolicy)
            .AddEndpointFilter<OpsEndpoints.OpsHostGateFilter>();

        group.MapGet("/status", async (HttpContext http, OpsSecurity security, IDataSetIngestor data, IBatchJournal journal, CancellationToken ct) =>
        {
            var auth = security.AuthenticateAgent(http, NoBody);
            return auth.Ok ? Results.Ok(new IngestionStatus(await data.CurrentRevisionAsync(ct), journal.Recent(20))) : Denied(auth);
        });

        group.MapGet("/snapshot", async (HttpContext http, OpsSecurity security, IDataSetIngestor data, CancellationToken ct) =>
        {
            var auth = security.AuthenticateAgent(http, NoBody);
            if (!auth.Ok) return Denied(auth);
            var (revision, database) = await data.SnapshotAsync(ct);
            http.Response.Headers[IngestionProtocol.RevisionHeader] = revision;
            return Results.Stream(async output =>
            {
                await using (database)
                await using (var zip = new GZipStream(output, CompressionLevel.Fastest, leaveOpen: true))
                    await database.CopyToAsync(zip, ct);
            }, "application/gzip", "companypaisa.db.gz");
        });

        group.MapGet("/batches/{batchId:guid}", async (Guid batchId, HttpContext http, OpsSecurity security, IDataSetIngestor data, CancellationToken ct) =>
        {
            var auth = security.AuthenticateAgent(http, NoBody);
            if (!auth.Ok) return Denied(auth);
            return await data.FindAsync(batchId.ToString("D"), ct) is { } result ? Results.Ok(result) : Results.NotFound();
        });

        group.MapPut("/batches/{batchId:guid}", PutBatch);

        group.MapGet("/files", (HttpContext http, OpsSecurity security, IFileStore files) =>
            security.AuthenticateAgent(http, NoBody) is { Ok: false } denied ? Denied(denied) : Results.Ok(files.List()));

        group.MapGet("/files/{name}", (string name, HttpContext http, OpsSecurity security, IFileStore files) =>
        {
            var auth = security.AuthenticateAgent(http, NoBody);
            if (!auth.Ok) return Denied(auth);
            if (files.Open(name) is not var (file, content)) return Results.NotFound();
            http.Response.Headers[IngestionProtocol.FileVersionHeader] = file.Version;
            return Results.Stream(content, "application/octet-stream");
        });

        group.MapPut("/files/{name}", PutFile);

        // Not audited: a worker calls every two minutes, and its runs are in the console already.
        group.MapPost("/leases/{name}", (string name, HttpContext http, OpsSecurity security, ILeases leases, CancellationToken ct) =>
            LeaseAsync<LeaseRequest>(name, http, security, r => (r.Token, r.Job, r.Due), (worker, r) => Results.Ok(leases.Take(name, worker, r)), ct));
        group.MapPost("/leases/{name}/release", (string name, HttpContext http, OpsSecurity security, ILeases leases, CancellationToken ct) =>
            LeaseAsync<LeaseRelease>(name, http, security, r => (r.Token, r.Job, r.Due), (worker, r) => { leases.Release(name, worker, r); return Results.NoContent(); }, ct));

        // A person, in the console: lets one refused batch remove what it asked to. The worker then sends it again.
        group.MapPost("/batches/{batchId:guid}/allow-removals", async (Guid batchId, HttpContext http, OpsSecurity security, OpsStore store, IBatchJournal journal, CancellationToken ct) =>
        {
            var auth = await security.AuthenticateHumanAsync(http, ct);
            if (!auth.Ok) return Denied(auth);
            var id = batchId.ToString("D");
            if (!journal.AllowRemovals(id, auth.Actor ?? "operator", DateTimeOffset.UtcNow)) return Results.NotFound();
            store.AppendAudit(auth.Actor ?? "operator", "human", OpsSecurity.ClientIp(http), "ingest:allow_removals", id, null, "ok");
            return Results.NoContent();
        });

        // Also a person's: the revisions there are, and going back to one (CP-194).
        group.MapGet("/revisions", async (HttpContext http, OpsSecurity security, IDataSetHistory history, CancellationToken ct) =>
            await security.AuthenticateHumanAsync(http, ct) is { Ok: false } denied ? Denied(denied) : Results.Ok(await history.ListAsync(ct)));

        group.MapPost("/revisions/{revision}/go-back", async (string revision, GoBackRequest request, HttpContext http, OpsSecurity security, OpsStore store,
            IDataSetHistory history, CancellationToken ct) =>
        {
            var auth = await security.AuthenticateHumanAsync(http, ct);
            if (!auth.Ok) return Denied(auth);
            void Audit(string note, string outcome) => store.AppendAudit(auth.Actor ?? "operator", "human", OpsSecurity.ClientIp(http), "ingest:go_back", revision, note, outcome);
            try
            {
                // Not the request's cancellation: once asked for, a closed tab mustn't decide.
                if (await history.GoBackAsync(revision, request.Current ?? "", CancellationToken.None) is not { } next) return Results.NotFound();
                Audit($"from {request.Current}, now revision {next}", "ok");
                return Results.Ok(new { revision = next });
            }
            catch (BatchRefusedException ex)
            {
                Audit($"{ex.Code}: {ex.Message}", "denied");
                return Refused(ex);
            }
        });
    }

    /// <param name="Current">The revision the console showed as current.</param>
    public sealed record GoBackRequest(string? Current);

    private static async Task<IResult> LeaseAsync<T>(string name, HttpContext http, OpsSecurity security,
        Func<T, (string? Token, string? Job, DateTimeOffset? Due)> parts, Func<string, T, IResult> handle, CancellationToken ct) where T : class
    {
        if (http.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limit) limit.MaxRequestBodySize = 4096;
        var (auth, body) = await security.AuthenticateAgentAsync(http, ct);
        if (!auth.Ok) return Denied(auth);
        T? request = null;
        try { request = JsonSerializer.Deserialize<T>(body, Json); } catch (JsonException) { }
        // A time ahead of now would make every run until then look done.
        return request is null || !FileNames.IsValid(name) || parts(request) is not ({ Length: > 0 and <= 100 }, { Length: > 0 and <= 100 }, var due) || due > DateTimeOffset.UtcNow + ClockSlack
            ? Refused(new BatchRefusedException(RefusalCode.Malformed, "Not a request for a turn."))
            : handle(auth.Actor!, request);
    }

    private static Task<IResult> PutBatch(Guid batchId, HttpContext http, OpsSecurity security, OpsStore store, IDataSetIngestor data,
        IOptions<IngestionOptions> options, CancellationToken ct) =>
        ReceiveAsync("ingest:batch", batchId.ToString("D"), http, security, store, options, async (worker, hash, file) =>
        {
            // Not the request's cancellation: a dropped connection mustn't decide how far a batch got.
            var result = await data.ApplyAsync(new IncomingBatch(batchId.ToString("D"), hash, worker, file), CancellationToken.None);
            return (result, result.Changed ? $"revision {result.Revision}" : "nothing new");
        }, ct);

    private static Task<IResult> PutFile(string name, HttpContext http, OpsSecurity security, OpsStore store, IFileStore files,
        IOptions<IngestionOptions> options, CancellationToken ct) => !FileNames.IsValid(name) ? Task.FromResult(Results.NotFound()) :
        ReceiveAsync("ingest:file", name, http, security, store, options, async (worker, hash, file) =>
        {
            var replaces = http.Request.Headers[IngestionProtocol.ReplacesHeader].FirstOrDefault();
            var stored = await Task.Run(() => files.Put(new IncomingFile(name, hash, worker, file, string.IsNullOrEmpty(replaces) ? null : replaces)), CancellationToken.None);
            return (stored, $"version {stored.Version[..8]}, {stored.Size:N0} bytes");
        }, ct);

    /// <summary>Takes in a signed body as a temporary file and hands it on; every outcome is audited.</summary>
    private static async Task<IResult> ReceiveAsync(string action, string subject, HttpContext http, OpsSecurity security, OpsStore store,
        IOptions<IngestionOptions> options, Func<string, string, string, Task<(object Result, string Note)>> apply, CancellationToken ct)
    {
        var declared = http.Request.Headers[IngestionProtocol.BodyHashHeader].FirstOrDefault()?.Trim().ToLowerInvariant() ?? "";
        var auth = security.AuthenticateAgent(http, declared);
        if (!auth.Ok) return Denied(auth);

        var max = options.Value.MaxBatchMegabytes * 1024L * 1024L;
        if (http.Request.ContentLength > max) return Refused(TooLarge(max));
        if (http.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limit) limit.MaxRequestBodySize = max;

        var file = Path.GetTempFileName();
        try
        {
            string hash;
            await using (var saved = File.Create(file)) hash = await SaveAsync(http.Request.Body, saved, max, ct);
            if (hash != declared) return Refused(new BatchRefusedException(RefusalCode.Malformed, "The body isn't the one that was signed."));

            // A large body takes a while to arrive; the key may have been cancelled meanwhile.
            if (string.IsNullOrEmpty(store.GetAgentSigningSecret(auth.Actor!)))
                return Results.Problem(detail: "The key was cancelled.", statusCode: StatusCodes.Status403Forbidden);

            var (result, note) = await apply(auth.Actor!, hash, file);
            store.AppendAudit(auth.Actor!, "agent", OpsSecurity.ClientIp(http), action, subject, note, "ok");
            return Results.Ok(result);
        }
        catch (BatchRefusedException ex)
        {
            store.AppendAudit(auth.Actor!, "agent", OpsSecurity.ClientIp(http), action, subject, $"{ex.Code}: {ex.Message}", "denied");
            return Refused(ex);
        }
        finally
        {
            File.Delete(file);
        }
    }

    private static BatchRefusedException TooLarge(long max) => new(RefusalCode.TooLarge, $"One upload can be {max / (1024 * 1024)} MB at most.");

    /// <summary>Copies the body to a file, hashing on the way, and stops at the limit whatever the headers said.</summary>
    private static async Task<string> SaveAsync(Stream body, Stream file, long max, CancellationToken ct)
    {
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = ArrayPool<byte>.Shared.Rent(1 << 16);
        try
        {
            long total = 0;
            for (int n; (n = await body.ReadAsync(buffer, ct)) > 0;)
            {
                if ((total += n) > max) throw TooLarge(max);
                sha.AppendData(buffer, 0, n);
                await file.WriteAsync(buffer.AsMemory(0, n), ct);
            }
            return Convert.ToHexStringLower(sha.GetHashAndReset());
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    private static IResult Denied(OpsSecurity.AuthResult auth) => Results.Problem(detail: auth.Reason, statusCode: auth.StatusCode);

    private static IResult Refused(BatchRefusedException ex) => Results.Problem(detail: ex.Message, title: "Refused; nothing changed.",
        statusCode: ex.Code switch
        {
            RefusalCode.TooLarge => StatusCodes.Status413PayloadTooLarge,
            RefusalCode.StaleRevision or RefusalCode.BatchIdReused => StatusCodes.Status409Conflict,
            RefusalCode.ChecksFailed or RefusalCode.TooManyRemovals or RefusalCode.MuchSmaller or RefusalCode.UnsupportedSchema => StatusCodes.Status422UnprocessableEntity,
            _ => StatusCodes.Status400BadRequest
        },
        extensions: new Dictionary<string, object?> { ["code"] = ex.Code.ToString() });
}
