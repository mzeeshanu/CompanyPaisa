using CompanyPaisa.Core;
using CompanyPaisa.Ingestion;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CompanyPaisa.Ingestion.Sqlite;

public static class DependencyInjection
{
    /// <summary>The SQLite data set behind <see cref="IDataSetIngestor"/> (settings: Ingestion).</summary>
    public static IServiceCollection AddSqliteIngestion(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddValidatedOptions<IngestionOptions>(configuration, IngestionOptions.SectionName)
            .Validate(o => !o.Enabled || !string.IsNullOrWhiteSpace(o.DatabasePath), "Ingestion:DatabasePath is needed when Ingestion:Enabled is true.")
            .Validate(o => !o.Enabled || !string.Equals(o.DatabasePath, o.SeedPath, StringComparison.OrdinalIgnoreCase),
                "Ingestion:DatabasePath must be a file of its own, not the one it starts from.");
        services.AddSingleton<IBatchJournal, SqliteBatchJournal>();
        services.AddSingleton<IDataSetIngestor, SqliteDataSetIngestor>();
        return services;
    }
}
