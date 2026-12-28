using CompanyPaisa.Api.Ops;
using CompanyPaisa.Archive;
using CompanyPaisa.Archive.S3;
using CompanyPaisa.Backups;
using CompanyPaisa.Core;
using CompanyPaisa.Core.Abstractions;
using CompanyPaisa.Core.Options;
using CompanyPaisa.Ingestion;
using CompanyPaisa.Ingestion.Sqlite;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Api.Composition;

/// <summary>What this server backs up, and where to: the bucket in Backups:Store (Cloudflare R2).</summary>
public static class BackupRegistration
{
    /// <summary>
    /// A restored copy lets no PC in until it gets a new key; the rows stay, so keys from the settings don't come back.
    /// </summary>
    internal const string RemoveAgentKeys = "UPDATE ops_agent_keys SET key_hash = '', key_ciphertext = ''; DELETE FROM ops_nonces";

    public static IServiceCollection AddCompanyPaisaBackups(this IServiceCollection services, IConfiguration configuration)
    {
        if (!services.AddDatabaseBackups(configuration)) return services;
        services.AddValidatedOptions<S3BlobStoreOptions>(configuration, BackupOptions.SectionName + ":Store");
        services.AddSingleton<IDeletableBlobStore>(sp => new S3BlobStore(sp.GetRequiredService<IOptions<S3BlobStoreOptions>>().Value));

        // The database the ingestion API owns or, while neither that nor the site uses it, the one the site came with.
        services.AddSingleton(sp =>
        {
            var ingestion = sp.GetRequiredService<IOptions<IngestionOptions>>().Value;
            var published = ingestion.Enabled || sp.GetRequiredService<IOptions<DataSourceOptions>>().Value.Provider == DataSourceProvider.Published;
            return new BackupSource("database", Resolve(sp.GetRequiredService<IFilePathResolver>(), published ? ingestion.DatabasePath : configuration["DataSource:Sqlite:Path"]), ReplacedWhole: true, RestoreWhenMissing: published);
        });
        // What jobs found and would need again; there once a worker has sent something.
        services.AddSingleton(sp =>
        {
            var ingestion = sp.GetRequiredService<IOptions<IngestionOptions>>().Value;
            return new BackupSource("files", Resolve(sp.GetRequiredService<IFilePathResolver>(), ingestion.DatabasePath) is { Length: > 0 } path
                ? SqliteFileStore.PathFor(path) : "", RestoreWhenMissing: ingestion.Enabled);
        });
        services.AddSingleton(sp => new BackupSource("ops", Resolve(sp.GetRequiredService<IFilePathResolver>(), sp.GetRequiredService<IOptions<OpsOptions>>().Value.DbPath), RemoveAgentKeys));
        if (string.Equals(configuration["Analytics:Provider"], "Sqlite", StringComparison.OrdinalIgnoreCase))
            services.AddSingleton(sp => new BackupSource("analytics", Resolve(sp.GetRequiredService<IFilePathResolver>(), configuration["Analytics:SqlitePath"])));
        return services;
    }

    private static string Resolve(IFilePathResolver paths, string? path) => string.IsNullOrWhiteSpace(path) ? "" : paths.Resolve(path);
}
