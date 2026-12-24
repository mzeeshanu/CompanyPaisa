using System.Buffers;
using System.IO.Compression;
using System.Security.Cryptography;
using CompanyPaisa.Ingestion;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Api.Ops;

public sealed record IngestionStatus(string Revision, IReadOnlyList<BatchAttempt> Recent);

/// <summary>
/// <c>/ops/ingest/v1</c>: how a worker gets the current data set and sends back what a job changed (ADR 0003). Same host
/// gate and signed requests as the agent's other calls. The addresses only exist when Ingestion:Enabled is true.
/// </summary>
public static class IngestionEndpoints
{
    /// <summary>SHA-256 of the body in lowercase hex. It is what the signature covers, so a stranger is turned away before sending 50 MB.</summary>
    public const string BodyHashHeader = "X-Agent-Content-SHA256";
    public const string RevisionHeader = "X-Data-Revision";
    /// <summary>Calls a minute from one address, counted before anything is checked, so guessing keys is slow too.</summary>
    public const string RateLimitPolicy = "ingestion";

    private static readonly string NoBody = Convert.ToHexStringLower(SHA256.HashData([]));

    public static void MapCompanyPaisaIngestion(this WebApplication app)
    {
        if (!app.Services.GetRequiredService<IOptions<IngestionOptions>>().Value.Enabled) return;
        var group = app.MapGroup("/ops/ingest/v1").ExcludeFromDescription().RequireRateLimiting(RateLimitPolicy)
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
            http.Response.Headers[RevisionHeader] = revision;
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
    }

    private static async Task<IResult> PutBatch(Guid batchId, HttpContext http, OpsSecurity security, OpsStore store, IDataSetIngestor data,
        IOptions<IngestionOptions> options, CancellationToken ct)
    {
        var declared = http.Request.Headers[BodyHashHeader].FirstOrDefault()?.Trim().ToLowerInvariant() ?? "";
        var auth = security.AuthenticateAgent(http, declared);
        if (!auth.Ok) return Denied(auth);

        var max = options.Value.MaxBatchMegabytes * 1024L * 1024L;
        if (http.Request.ContentLength > max) return Refused(new BatchRefusedException(RefusalCode.TooLarge, $"A batch can be {options.Value.MaxBatchMegabytes} MB at most."));
        if (http.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limit) limit.MaxRequestBodySize = max;

        var file = Path.GetTempFileName();
        try
        {
            string hash;
            await using (var saved = File.Create(file)) hash = await SaveAsync(http.Request.Body, saved, max, ct);
            if (hash != declared) return Refused(new BatchRefusedException(RefusalCode.Malformed, "The body isn't the one that was signed."));

            // A large batch takes a while to arrive; the key may have been cancelled meanwhile.
            if (string.IsNullOrEmpty(store.GetAgentSigningSecret(auth.Actor!)))
                return Results.Problem(detail: "The key was cancelled.", statusCode: StatusCodes.Status403Forbidden);

            var id = batchId.ToString("D");
            // Not the request's cancellation: a dropped connection mustn't decide how far a batch got.
            var result = await data.ApplyAsync(new IncomingBatch(id, hash, auth.Actor!, file), CancellationToken.None);
            store.AppendAudit(auth.Actor!, "agent", OpsSecurity.ClientIp(http), "ingest:batch", id, result.Changed ? $"revision {result.Revision}" : "nothing new", "ok");
            return Results.Ok(result);
        }
        catch (BatchRefusedException ex)
        {
            store.AppendAudit(auth.Actor!, "agent", OpsSecurity.ClientIp(http), "ingest:batch", batchId.ToString("D"), $"{ex.Code}: {ex.Message}", "denied");
            return Refused(ex);
        }
        finally
        {
            File.Delete(file);
        }
    }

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
                if ((total += n) > max) throw new BatchRefusedException(RefusalCode.TooLarge, $"A batch can be {max / (1024 * 1024)} MB at most.");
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

    private static IResult Refused(BatchRefusedException ex) => Results.Problem(detail: ex.Message, title: "The batch was refused; nothing changed.",
        statusCode: ex.Code switch
        {
            RefusalCode.TooLarge => StatusCodes.Status413PayloadTooLarge,
            RefusalCode.StaleRevision or RefusalCode.BatchIdReused => StatusCodes.Status409Conflict,
            RefusalCode.ChecksFailed or RefusalCode.TooManyRemovals or RefusalCode.UnsupportedSchema => StatusCodes.Status422UnprocessableEntity,
            _ => StatusCodes.Status400BadRequest
        },
        extensions: new Dictionary<string, object?> { ["code"] = ex.Code.ToString() });
}
