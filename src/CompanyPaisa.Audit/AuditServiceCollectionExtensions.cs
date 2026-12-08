using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Audit;

public sealed class AuditOptions
{
    public const string SectionName = "Audit";

    /// <summary>Every run's findings (decided: beside facts.db, E:\CompanyPaisa\audit.db).</summary>
    [Required] public string AuditDb { get; set; } = "";

    /// <summary>The first fiscal year the site's SEC history covers: an earlier year the filings have is not reported as
    /// missing (the site starts its SEC history in 2016).</summary>
    public int FirstYear { get; set; } = 2016;

    /// <summary>How many years the site shows per company (the importer's History:Years): a filing's year older than the
    /// company's latest published year less this is outside the window, not missing (CP-109: 412 of 642 "missing" years).</summary>
    [System.ComponentModel.DataAnnotations.Range(1, 50)] public int HistoryYears { get; set; } = 10;

    /// <summary>Stop publishing figures the audit doesn't support. Off: report only (Zee, 2026-12-02). Not read yet; the
    /// publish stage will.</summary>
    public bool BlockOnGap { get; set; }
}

public static class AuditServiceCollectionExtensions
{
    /// <summary>The verdict policy, the rules and audit.db. Registers no HTTP client: the audit reads files only.</summary>
    public static IServiceCollection AddAudit(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<AuditOptions>().Bind(configuration.GetSection(AuditOptions.SectionName))
            .ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton<IVerdictPolicy, VerdictPolicy>();
        services.AddSingleton<IAuditRule, ScaleRule>();
        services.AddSingleton<IAuditRule, SignRule>();
        services.AddSingleton<IAuditRule, LenderRevenueRule>();
        services.AddSingleton<IAuditRule, ShareholdersShareRule>();
        services.AddSingleton<IAuditRule, RevenueBelowNetIncomeRule>();
        services.AddSingleton<IAuditor, Auditor>();
        services.AddSingleton<IAuditStore>(sp => new SqliteAuditStore(sp.GetRequiredService<IOptions<AuditOptions>>().Value.AuditDb));
        return services;
    }
}
