using CompanyPaisa.Api.Analytics;
using CompanyPaisa.Api.Composition;
using CompanyPaisa.Api.Endpoints;
using CompanyPaisa.Api.Ops;
using CompanyPaisa.Api.Options;
using CompanyPaisa.Api.Security;
using CompanyPaisa.Backups;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// Hosting platforms (Railway, Render, Heroku…) tell the app which port to listen on via PORT.
if (Environment.GetEnvironmentVariable("PORT") is { Length: > 0 } port &&
    string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))
{
    builder.WebHost.UseUrls($"http://*:{port}");   // all interfaces, IPv4 and IPv6 (Railway's private network is IPv6)
}

builder.Services.AddCompanyPaisa(builder.Configuration);

// Cloudflare's visitor location headers can hold non-ASCII place names ("Zürich"); read those as UTF-8.
builder.WebHost.ConfigureKestrel(k => k.RequestHeaderEncodingSelector = name =>
    name.StartsWith("cf-", StringComparison.OrdinalIgnoreCase) ? System.Text.Encoding.UTF8 : null);

var hosting = builder.Configuration.GetSection(HostingOptions.SectionName).Get<HostingOptions>() ?? new HostingOptions();
if (hosting.TrustForwardedHeaders)
{
    builder.Services.Configure<ForwardedHeadersOptions>(o =>
    {
        o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        // The platform's proxy addresses aren't known in advance.
        o.KnownIPNetworks.Clear();
        o.KnownProxies.Clear();
    });
}

var app = builder.Build();
var api = app.Services.GetRequiredService<IOptions<ApiOptions>>().Value;

if (hosting.TrustForwardedHeaders) app.UseForwardedHeaders();   // must run first
app.UsePublicHost();                // one address for search engines: other hosts redirect to Hosting:PublicOrigin
app.UseExceptionHandler();
app.UseStatusCodePages();
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    // Not in development: the React dev server calls the API over plain http://localhost:5104.
    if (hosting.UseHttpsRedirection) app.UseHttpsRedirection();
}

// The React build is copied into wwwroot at publish time; serve it when present. The home page isn't a static file:
// MapCompanyPaisaPages serves it with its content.
app.UseStaticFiles(new StaticFileOptions
{
    // Vite names everything in /assets after its content, so a file there never changes: browsers and Cloudflare keep it a
    // year. index.html, og-image.png and other unhashed files keep the default (they can change under the same name).
    OnPrepareResponse = context =>
    {
        if (context.Context.Request.Path.StartsWithSegments("/assets"))
            context.Context.Response.Headers.CacheControl = CompanyPaisa.Api.HttpCachePolicy.ImmutableAsset;
    }
});

app.UseCors(ApiServiceCollectionExtensions.CorsPolicy);
app.UseNoIndexForNonPages();
app.UseSearchCrawlers();            // before the rate limiter, which leaves verified crawlers alone
app.UseRateLimiter();

if (api.EnableOpenApi)
{
    app.MapOpenApi();                       // /openapi/v1.json
    if (api.EnableSwaggerUi)
        app.UseSwaggerUI(o =>
        {
            o.SwaggerEndpoint("/openapi/v1.json", "CompanyPaisa API v1");
            o.DocumentTitle = "CompanyPaisa API";
        });                                 // /swagger
}

app.MapCompanyPaisaApiV1();
app.MapCompanyPaisaOps();           // /ops/*: private control plane, only on Ops:Host (404 on public hosts)
app.MapCompanyPaisaIngestion();     // /ops/ingest/v1/*: the workers' way to change the data; not there unless Ingestion:Enabled
app.MapCompanyPaisaAnalytics();
app.MapCompanyPaisaPages();         // /, /company/{ticker}, /executive/{personId}, /near/…: the app's HTML with the page's title and content
app.MapSiteSession();               // /api/session: the website's pass to the API (pages carry no cookie, so they can be cached)
app.MapHealthChecks("/health");
app.MapMemoryReport();              // /health/memory: what the process is holding, behind the dashboard key

// Client-side routes of the React app (anything that isn't an API, docs, health or a real file).
app.MapFallbackToFile("{*path:regex(^(?!api/|ops/|openapi/|swagger|health|assets/).*$)}", "index.html");

await app.Services.RestoreMissingDatabasesAsync();   // an empty disk gets the newest backups, before anything reads the data
app.Run();

/// <summary>Exposed so integration tests can host the app with WebApplicationFactory.</summary>
public partial class Program;

