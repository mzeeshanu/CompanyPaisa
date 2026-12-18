namespace CompanyPaisa.Contracts;

/// <summary>
/// Aggregated macro money-flow, state/city/company vs. country GDP, executive vs. worker, and fun-fact data for /stories.
/// All monetary figures are normalized to whole USD so cross-market comparisons are apples-to-apples.
/// </summary>
public sealed record ReportsOverviewResponse(
    int TotalCompanies,
    decimal TotalRevenueUsd,
    decimal TotalNetIncomeUsd,
    decimal TotalSpentUsd,
    IReadOnlyList<SectorFlowDto> Sectors,
    IReadOnlyList<CompanyFlowDto> TopCompanies,
    IReadOnlyList<MacroComparisonDto> StateVsCountry,
    IReadOnlyList<MacroComparisonDto> CityVsCountry,
    IReadOnlyList<MacroComparisonDto> CompanyVsCountry,
    IReadOnlyList<ExecutiveBenchmarkDto> TopExecutives,
    MedianWorkerBenchmarkDto UsMedianWorker,
    IReadOnlyList<FunFactDto> FunFacts,
    string GdpSource);

public sealed record SectorFlowDto(
    string Sector,
    int CompanyCount,
    decimal RevenueUsd,
    decimal NetIncomeUsd,
    decimal SpentUsd);

public sealed record CompanyFlowDto(
    string Ticker,
    string Name,
    string Sector,
    string? City,
    string? State,
    decimal RevenueUsd,
    decimal NetIncomeUsd,
    decimal SpentUsd,
    int? Employees);

public sealed record MacroComparisonDto(
    string Kind,
    string Label,
    string Subtitle,
    decimal RevenueUsd,
    string CountryName,
    decimal CountryGdpUsd,
    string? Ticker = null,
    string? PlaceSlug = null);

public sealed record ExecutiveBenchmarkDto(
    string PersonId,
    string Name,
    string Title,
    string Ticker,
    string CompanyName,
    int Year,
    decimal TotalPayUsd);

public sealed record MedianWorkerBenchmarkDto(
    string Description,
    decimal AnnualPayUsd,
    string Period,
    string Source,
    string SourceUrl);

public sealed record FunFactDto(
    string Category,
    string Headline,
    string Detail,
    string? Ticker = null);
