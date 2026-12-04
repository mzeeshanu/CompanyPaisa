using System.ComponentModel.DataAnnotations;
using CompanyPaisa.Extraction.DataSets;
using CompanyPaisa.Extraction.Statements;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Extraction;

public sealed class ExtractionOptions
{
    public const string SectionName = "Extraction";

    /// <summary>facts.db: the readers' output, beside the archive and never inside it (decided: E:\CompanyPaisa\facts.db).</summary>
    [Required] public string FactsDb { get; set; } = "";
}

public static class ExtractionServiceCollectionExtensions
{
    /// <summary>Readers A and B (per filing), reader D (the SEC's quarterly data sets), the archive-backed loader and facts.db. Needs <c>AddArchiveStore()</c> for the archive and
    /// catalog. Registers no HTTP client: extraction reads the archive only.</summary>
    public static IServiceCollection AddExtraction(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ExtractionOptions>().Bind(configuration.GetSection(ExtractionOptions.SectionName))
            .ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton<ArchiveFilings>();
        services.AddSingleton<IFactReader, CompanyFactsReader>();
        services.AddSingleton<IFactReader, StatementReader>();
        services.AddSingleton<IFactsStore>(sp => new SqliteFactsStore(sp.GetRequiredService<IOptions<ExtractionOptions>>().Value.FactsDb));
        services.AddSingleton<IExtractor, Extractor>();
        services.AddSingleton<IDataSetExtractor, DataSetExtractor>();
        return services;
    }
}
