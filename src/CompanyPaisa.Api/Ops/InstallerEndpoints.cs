using Microsoft.AspNetCore.Http.Features;
using Microsoft.Net.Http.Headers;

namespace CompanyPaisa.Api.Ops;

public sealed record InstallersResponse(bool Available, int PartBytes, IReadOnlyList<InstallerRelease> Releases);
public sealed record FinishInstallerRequest(long Size, string Sha256);

/// <summary>
/// The console's installer downloads (CP-210): only for the person signed in, never public. Uploading too: a PC's key can't,
/// so a lost PC can't put a program of somebody else's here.
/// </summary>
public static class InstallerEndpoints
{
    public static void MapInstallers(this RouteGroupBuilder ops)
    {
        var group = ops.MapGroup("/installers").AddEndpointFilter<SignedInFilter>();

        group.MapGet("", async (InstallerStore store, CancellationToken ct) =>
            Results.Ok(new InstallersResponse(store.IsAvailable, InstallerStore.PartBytes, await store.ListAsync(ct))));

        group.MapGet("/{version}/download", async (string version, HttpContext http, InstallerStore store, OpsStore ops, CancellationToken ct) =>
        {
            if (await store.FindAsync(version, ct) is not { } release) return Results.NotFound();
            ops.AppendAudit(Actor(http), "human", OpsSecurity.ClientIp(http), "installer:download", version, null, "ok");
            http.Response.ContentType = "application/octet-stream";
            http.Response.ContentLength = release.Size;   // so a download that breaks off shows as failed
            http.Response.Headers.ContentDisposition = new ContentDispositionHeaderValue("attachment") { FileName = release.FileName }.ToString();
            http.Response.Headers.XContentTypeOptions = "nosniff";
            await store.WriteAsync(release, http.Response.Body, ct);
            return Results.Empty;
        });

        group.MapPut("/{version}/parts/{part:int}", async (string version, int part, HttpContext http, InstallerStore store, CancellationToken ct) =>
        {
            if (http.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limit) limit.MaxRequestBodySize = InstallerStore.PartBytes;
            if (http.Request.ContentLength is not (> 0 and <= InstallerStore.PartBytes) || http.Request.ContentLength is not { } length) return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
            var bytes = new byte[length];
            await http.Request.Body.ReadExactlyAsync(bytes, ct);
            await store.AddPartAsync(version, part, bytes, ct);
            return Results.NoContent();
        });

        group.MapPost("/{version}/finish", async (string version, FinishInstallerRequest request, HttpContext http, InstallerStore store, OpsStore ops, CancellationToken ct) =>
        {
            var release = await store.FinishAsync(version, request.Size, request.Sha256 ?? "", Actor(http), ct);
            ops.AppendAudit(Actor(http), "human", OpsSecurity.ClientIp(http), "installer:upload", version, release.Sha256, "ok");
            return Results.Ok(release);
        });
    }

    /// <summary>On the whole group, so an endpoint added later can't forget it.</summary>
    internal sealed class SignedInFilter(OpsSecurity security) : IEndpointFilter
    {
        public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
        {
            var http = context.HttpContext;
            var auth = await security.AuthenticateHumanAsync(http, http.RequestAborted);
            if (!auth.Ok) return Results.Problem(detail: auth.Reason, statusCode: auth.StatusCode);
            http.Items[typeof(InstallerEndpoints)] = auth.Actor ?? "operator";
            try { return await next(context); }
            catch (InstallerRefusedException ex) { return Results.Problem(detail: ex.Message, statusCode: StatusCodes.Status409Conflict); }
        }
    }

    private static string Actor(HttpContext http) => (string)http.Items[typeof(InstallerEndpoints)]!;
}
