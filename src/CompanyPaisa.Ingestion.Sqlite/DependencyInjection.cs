using CompanyPaisa.Core;
using CompanyPaisa.Core.Abstractions;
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
            .Validate(o => !string.IsNullOrWhiteSpace(o.DatabasePath), "Ingestion:DatabasePath is needed.")
            .Validate(o => !string.Equals(o.DatabasePath, o.SeedPath, StringComparison.OrdinalIgnoreCase),
                "Ingestion:DatabasePath must be a file of its own, not the one it starts from.");
        services.AddSingleton<PublishedDatabase>();
        services.AddSingleton<IBatchJournal, SqliteBatchJournal>();
        services.AddSingleton<IFileStore, SqliteFileStore>();
        services.AddSingleton<ILeases, SqliteLeases>();
        services.AddSingleton<Publication>();
        services.AddSingleton<IDataSetIngestor, SqliteDataSetIngestor>();
        services.AddSingleton<IDataSetHistory, SqliteDataSetHistory>();
        return services;
    }

    /// <summary>The site reads the database the ingestion API owns; needs <see cref="AddSqliteIngestion"/> as well.</summary>
    public static IServiceCollection AddPublishedDataSource(this IServiceCollection services)
    {
        services.AddSingleton<PublishedCompanyRepository>();
        services.AddSingleton<ICompanyRepository>(sp => sp.GetRequiredService<PublishedCompanyRepository>());
        services.AddSingleton<IPublishedDataReader>(sp => sp.GetRequiredService<PublishedCompanyRepository>());
        return services;
    }
}
