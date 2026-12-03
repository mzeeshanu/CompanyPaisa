using CompanyPaisa.Archive.Sec;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Archive;

public static class ArchiveServiceCollectionExtensions
{
    /// <summary>The archive on the local disk at Archive:Root, its catalog, and the SEC source. One composition root for
    /// every host that archives (the archiver tool now, the jobs agent later).</summary>
    public static IServiceCollection AddFilingArchive(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ArchiveOptions>().Bind(configuration.GetSection(ArchiveOptions.SectionName))
            .ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton<IValidateOptions<ArchiveOptions>, ArchiveOptionsValidator>();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IBlobStore>(sp => new LocalDiskBlobStore(sp.GetRequiredService<IOptions<ArchiveOptions>>().Value.Root));
        services.AddSingleton<IArchiveCatalog>(sp =>
            new SqliteArchiveCatalog(Path.Combine(sp.GetRequiredService<IOptions<ArchiveOptions>>().Value.Root, FileArchive.CatalogFileName)));
        services.AddSingleton<IArchive, FileArchive>();
        services.AddHttpClient(nameof(SecFetcher), http => http.Timeout = TimeSpan.FromMinutes(5))
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                AllowAutoRedirect = false,   // SecFetcher follows redirects itself, only within sec.gov
                AutomaticDecompression = System.Net.DecompressionMethods.GZip | System.Net.DecompressionMethods.Deflate
            });
        // One fetcher for the whole process, so its pace holds across every worker.
        services.AddSingleton<ISecFetcher>(sp => ActivatorUtilities.CreateInstance<SecFetcher>(sp,
            sp.GetRequiredService<IHttpClientFactory>().CreateClient(nameof(SecFetcher))));
        services.AddSingleton<ISecArchiver, SecArchiver>();
        return services;
    }
}

internal sealed class ArchiveOptionsValidator : IValidateOptions<ArchiveOptions>
{
    public ValidateOptionsResult Validate(string? name, ArchiveOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.Root) || !Path.IsPathRooted(options.Root))
            return ValidateOptionsResult.Fail("Archive:Root must be an absolute folder (decided: E:\\CompanyPaisa\\archive).");
        return ValidateOptionsResult.Success;
    }
}
