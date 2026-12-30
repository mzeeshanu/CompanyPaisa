using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using CompanyPaisa.Analytics;
using CompanyPaisa.Analytics.Postgres;
using CompanyPaisa.Analytics.Sqlite;
using CompanyPaisa.Api.Analytics;
using CompanyPaisa.Api.Endpoints;
using CompanyPaisa.Api.Errors;
using CompanyPaisa.Api.Ops;
using CompanyPaisa.Api.Options;
using CompanyPaisa.Api.Security;
using CompanyPaisa.Core;
using CompanyPaisa.Core.Abstractions;
using CompanyPaisa.Core.Options;
using CompanyPaisa.Data.Excel;
using CompanyPaisa.Data.Sqlite;
using CompanyPaisa.EdgeCache;
using CompanyPaisa.EdgeCache.Cloudflare;
using CompanyPaisa.Infrastructure;
using CompanyPaisa.Ingestion;
using CompanyPaisa.Ingestion.Sqlite;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;


namespace CompanyPaisa.Api.Composition;

public static class ApiServiceCollectionExtensions
{
    public const string CorsPolicy = "external-origins";

    /// <summary>Composition root: wires every layer together from configuration.</summary>
    public static IServiceCollection AddCompanyPaisa(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddCompanyPaisaCore(configuration);
        services.AddCompanyPaisaInfrastructure(configuration);
        services.AddCompanyPaisaDataSource(configuration);
        services.AddCompanyPaisaApi(configuration);
        services.AddCompanyPaisaWebAnalytics(configuration);
        services.AddCompanyPaisaEdgeCache(configuration, AddEdgeCacheAdapters);   // EdgeCache: empty the CDN's copy of the pages after each deploy
        services.Configure<OpsOptions>(configuration.GetSection(OpsOptions.SectionName));
        services.AddHttpClient("ops-jwks", c => c.Timeout = TimeSpan.FromSeconds(10));
        services.AddHttpClient("ops-alerts", c => c.Timeout = TimeSpan.FromSeconds(10));
        services.AddSingleton<OpsStore>();
        services.AddSingleton<OpsSecurity>();
        services.AddSingleton<IOpsAlertNotifier, OpsAlertNotifier>();
        services.AddSingleton<OpsDataConfidenceService>();
        services.AddSqliteIngestion(configuration);   // Ingestion: the API that owns the database (ADR 0003); off unless enabled
        services.AddCompanyPaisaBackups(configuration);   // Backups: a copy a day of the server's databases to Cloudflare R2; off unless enabled
        services.AddSingleton(sp => new InstallerStore(sp.GetService<CompanyPaisa.Archive.IDeletableBlobStore>()));   // the worker's installers, in the backups' bucket
        services.AddSingleton<IndexHtml>();
        services.AddScoped<PageRenderer>();
        return services;
    }

    /// <summary>
    /// How each <see cref="DataSourceProvider"/> registers itself. Adding a data source means adding one entry here
    /// and one member to the enum; nothing else in the composition root changes.
    /// </summary>
    private static readonly Dictionary<DataSourceProvider, Func<IServiceCollection, IConfiguration, IServiceCollection>> DataSources = new()
    {
        [DataSourceProvider.Sqlite] = static (services, configuration) => services.AddSqliteDataSource(configuration),
        [DataSourceProvider.Excel] = static (services, configuration) => services.AddExcelDataSource(configuration),
        [DataSourceProvider.Published] = static (services, _) => services.AddPublishedDataSource()
    };

    /// <summary>Picks the <see cref="ICompanyRepository"/> implementation named in DataSource:Provider.</summary>
    public static IServiceCollection AddCompanyPaisaDataSource(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddValidatedOptions<DataSourceOptions>(configuration, DataSourceOptions.SectionName);

        // Read here as well as binding the options above: which repository to register is decided while the container
        // is still being built, before anything can resolve IOptions. Matched by name (any case) rather than left to the
        // binder, so a wrong value fails at startup with the supported names instead of a bare conversion error.
        var name = configuration[$"{DataSourceOptions.SectionName}:{nameof(DataSourceOptions.Provider)}"] ?? nameof(DataSourceProvider.Sqlite);
        var provider = DataSources.Keys.Cast<DataSourceProvider?>()
            .FirstOrDefault(p => string.Equals(p.ToString(), name.Trim(), StringComparison.OrdinalIgnoreCase));

        return provider is { } known
            ? DataSources[known](services, configuration)
            : throw new InvalidOperationException(
                $"DataSource:Provider '{name}' isn't supported. Supported: {string.Join(", ", DataSources.Keys)}.");
    }

    /// <summary>
    /// The analytics adapters this host ships. Adding a provider means adding its project reference and one call here;
    /// Analytics:Provider then picks it by name.
    /// </summary>
    public static void AddAnalyticsAdapters(AnalyticsAdapters adapters) => adapters.AddSqlite().AddPostgres();

    /// <summary>The edge cache adapters this build ships (each its own project); EdgeCache:Provider then picks one by name.</summary>
    public static void AddEdgeCacheAdapters(EdgeCacheAdapters adapters) => adapters.AddCloudflare();

    /// <summary>
    /// The site's own visitor analytics (Analytics:Provider). When a store is configured, the tracker that reads visitor details
    /// from each request replaces Core's do-nothing one; otherwise nothing is recorded.
    /// </summary>
    public static IServiceCollection AddCompanyPaisaWebAnalytics(this IServiceCollection services, IConfiguration configuration)
    {
        if (services.AddCompanyPaisaAnalytics(configuration, AddAnalyticsAdapters).Enabled)
        {
            services.AddHttpContextAccessor();
            services.AddSingleton<HttpAnalyticsTracker>();
            services.AddSingleton<IAnalyticsTracker>(sp => sp.GetRequiredService<HttpAnalyticsTracker>());
        }
        return services;
    }

    private static void AddCompanyPaisaApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddValidatedOptions<ApiOptions>(configuration, ApiOptions.SectionName);
        services.AddValidatedOptions<UiOptions>(configuration, UiOptions.SectionName);
        services.AddValidatedOptions<HostingOptions>(configuration, HostingOptions.SectionName);
        services.AddOptions<FeatureOptions>().Bind(configuration.GetSection(FeatureOptions.SectionName));

        services.AddSingleton<ClientIpReader>();
        services.AddSingleton<IApiKeyValidator, ApiKeyValidator>();
        services.AddScoped<ApiKeyEndpointFilter>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<SiteSessions>();
        services.AddMemoryCache();
        services.AddSingleton<SearchCrawlers>();

        services.ConfigureHttpJsonOptions(o =>
        {
            o.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
            o.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
        });

        services.AddProblemDetails();
        services.AddExceptionHandler<ProblemDetailsExceptionHandler>();
        services.AddOpenApi();

        // The limits read the settings and the caller's key through injected services, not the request's service provider.
        services.AddRateLimiter(_ => { });
        services.AddOptions<RateLimiterOptions>().Configure<IOptionsMonitor<ApiOptions>, IApiKeyValidator, ClientIpReader, IOptions<IngestionOptions>>((o, apiOptions, keys, ips, ingestion) =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            // Hourly caps per visitor IP on top of the per-minute one: API calls without a key, and server-rendered pages.
            // Search engines' crawlers (checked by their DNS) aren't capped: they read every page.
            o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            {
                if (SearchCrawlers.IsVerified(context)) return RateLimitPartition.GetNoLimiter("unlimited");
                var path = context.Request.Path.Value ?? "";
                var limits = apiOptions.CurrentValue.RateLimits;
                int? perHour = null;
                string? partition = null;
                if (path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase))
                {
                    var caller = keys.Identify(context);
                    if (!caller.IsKeyed) (perHour, partition) = (limits.AnonymousPerHour, "api-hour:" + caller.PartitionKey);
                }
                else if (SitePages.IsRenderedPage(path))
                {
                    (perHour, partition) = (limits.PagesPerHour, "pages-hour:" + ips.Read(context));
                }
                return perHour is { } permits
                    ? RateLimitPartition.GetFixedWindowLimiter(partition!, _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = permits, Window = TimeSpan.FromHours(1), QueueLimit = 0
                    })
                    : RateLimitPartition.GetNoLimiter("unlimited");
            });
            o.AddPolicy(IngestionEndpoints.RateLimitPolicy, context => RateLimitPartition.GetFixedWindowLimiter("ingestion:" + ips.Read(context),
                _ => new FixedWindowRateLimiterOptions { PermitLimit = ingestion.Value.RequestsPerMinute, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
            o.AddPolicy(V1Endpoints.RateLimitPolicy, context =>
            {
                var caller = keys.Identify(context);
                var limits = apiOptions.CurrentValue.RateLimits;
                // A crawler rendering pages makes a page's worth of API calls for each one: give it an app's allowance.
                var crawler = !caller.IsKeyed && SearchCrawlers.IsVerified(context);
                return RateLimitPartition.GetFixedWindowLimiter(crawler ? "crawler:" + caller.PartitionKey : caller.PartitionKey, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = caller.IsKeyed || crawler ? limits.KeyedPerMinute : limits.AnonymousPerMinute,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                });
            });
        });

        var origins = configuration.GetSection(ApiOptions.SectionName).Get<ApiOptions>()?.CorsAllowedOrigins ?? [];
        services.AddCors(o => o.AddPolicy(CorsPolicy, p => p.WithOrigins([.. origins]).WithMethods("GET").AllowAnyHeader()));

        services.AddHealthChecks().AddCheck<DataSourceHealthCheck>("data-source");
    }
}

/// <summary>Healthy when the data source loads and has at least one company.</summary>
public sealed class DataSourceHealthCheck(ICompanyRepository repository) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        try
        {
            var (companies, locations) = await repository.GetCountsAsync(ct);
            var meta = await repository.GetMetadataAsync(ct);
            var data = new Dictionary<string, object> { ["companies"] = companies, ["locations"] = locations, ["version"] = meta.DataVersion, ["sample"] = meta.IsSampleData };
            return companies > 0 ? HealthCheckResult.Healthy("Data loaded", data) : HealthCheckResult.Degraded("No companies loaded", data: data);
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Data source failed to load", ex);
        }
    }
}
