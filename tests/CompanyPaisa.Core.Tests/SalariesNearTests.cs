using CompanyPaisa.Core.Abstractions;
using CompanyPaisa.Core.Domain;
using CompanyPaisa.Core.Features.Salaries;

namespace CompanyPaisa.Core.Tests;

public sealed class SalariesNearTests
{
    private sealed class StubRepo(IReadOnlyList<Company> companies, IReadOnlyList<JobSalary> salaries) : ICompanyRepository
    {
        public Task<IReadOnlyList<Company>> GetCompaniesAsync(CancellationToken ct = default) => Task.FromResult(companies);
        public Task<IReadOnlyList<Company>> GetCompaniesAsync(IEnumerable<string> companyIds, CancellationToken ct = default) => Task.FromResult(companies);
        public Task<Company?> GetCompanyAsync(string idOrTicker, CancellationToken ct = default) => Task.FromResult<Company?>(null);
        public Task<IReadOnlyList<CompanyLocation>> GetAllLocationsAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<CompanyLocation>>([]);
        public Task<IReadOnlyList<CompanyLocation>> GetLocationsAsync(string companyId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<CompanyLocation>>([]);
        public Task<IReadOnlyList<CompanyLocation>> GetLocationsAsync(IEnumerable<string> companyIds, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<CompanyLocation>>([]);
        public Task<IReadOnlyList<CompanyLocation>> GetLocationsWithinAsync(GeoBoundingBox box, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<CompanyLocation>>([]);
        public Task<IReadOnlyList<FinancialPeriod>> GetFinancialsAsync(string companyId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<FinancialPeriod>>([]);
        public Task<IReadOnlyDictionary<string, IReadOnlyList<FinancialPeriod>>> GetFinancialsAsync(IEnumerable<string> companyIds, CancellationToken ct = default) => Task.FromResult<IReadOnlyDictionary<string, IReadOnlyList<FinancialPeriod>>>(new Dictionary<string, IReadOnlyList<FinancialPeriod>>());
        public Task<IReadOnlyList<ExecutiveCompensation>> GetExecutiveCompensationAsync(string companyId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<ExecutiveCompensation>>([]);
        public Task<IReadOnlyList<ExecutiveCompensation>> GetExecutiveCompensationAsync(IEnumerable<string> companyIds, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<ExecutiveCompensation>>([]);
        public Task<IReadOnlyList<ExecutiveCompensation>> GetCompensationForPeopleAsync(IEnumerable<string> personIds, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<ExecutiveCompensation>>([]);
        public Task<Person?> GetPersonAsync(string personId, CancellationToken ct = default) => Task.FromResult<Person?>(null);
        public Task<IReadOnlyList<JoiningDate>> GetJoiningDatesAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<JoiningDate>>([]);
        public Task<IReadOnlyList<NewExecutive>> GetNewExecutivesAsync(IEnumerable<string> companyIds, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<NewExecutive>>([]);
        public Task<IReadOnlyList<WorkerPay>> GetWorkerPayAsync(string companyId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<WorkerPay>>([]);
        public Task<IReadOnlyList<JobSalary>> GetJobSalariesAsync(string companyId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<JobSalary>>(salaries.Where(s => s.CompanyId == companyId).ToList());
        public Task<IReadOnlyList<JobSalary>> GetAllJobSalariesAsync(CancellationToken ct = default) => Task.FromResult(salaries);
        public Task<IReadOnlyList<JobSalarySource>> GetJobSalarySourcesAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<JobSalarySource>>([]);
        public Task<IReadOnlyList<string>> GetSectorsAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<string>>([]);
        public Task<DataSetMetadata> GetMetadataAsync(CancellationToken ct = default) => Task.FromResult(new DataSetMetadata("test", null, true, DateTimeOffset.UtcNow));
        public Task<(int Companies, int Locations)> GetCountsAsync(CancellationToken ct = default) => Task.FromResult((companies.Count, 0));
    }

    [Fact]
    public async Task FiltersByRadius_TitleTokens_Source_AndComputesMedian()
    {
        var co1 = new Company { CompanyId = "c1", Ticker = "ADBE", Name = "Adobe Inc.", Exchange = "NASDAQ", Sector = "Software & IT", Currency = "USD" };
        var co2 = new Company { CompanyId = "c2", Ticker = "MSFT", Name = "Microsoft Corp", Exchange = "NASDAQ", Sector = "Software & IT", Currency = "USD" };
        var lehi = new GeoPoint(40.3916, -111.8508);
        var redmond = new GeoPoint(47.6740, -122.1215);

        var rows = new List<JobSalary>
        {
            new() { CompanyId = "c1", Source = JobSalary.VisaFilings, Title = "Senior Software Engineer", Occupation = "Software Developers", City = "Lehi", State = "UT", Point = lehi, Filings = 18, Low = 145000, Median = 165000, High = 185000, Min = 135000, Max = 210000 },
            new() { CompanyId = "c1", Source = JobSalary.JobAds, Title = "Software Engineer II", Occupation = "Software Developers", City = "Lehi", State = "UT", Point = lehi, Filings = 4, Low = 130000, Median = 150000, High = 170000, Min = 125000, Max = 180000, Url = "https://careers.adobe.com/1" },
            new() { CompanyId = "c1", Source = JobSalary.VisaFilings, Title = "Product Manager", Occupation = "Marketing Managers", City = "Lehi", State = "UT", Point = lehi, Filings = 6, Low = 140000, Median = 160000, High = 180000, Min = 130000, Max = 195000 },
            new() { CompanyId = "c2", Source = JobSalary.VisaFilings, Title = "Senior Software Engineer", Occupation = "Software Developers", City = "Redmond", State = "WA", Point = redmond, Filings = 120, Low = 175000, Median = 195000, High = 220000, Min = 160000, Max = 260000 },
        };

        var handler = new GetSalariesNearHandler(new StubRepo([co1, co2], rows));
        var res = await handler.HandleAsync(new GetSalariesNearQuery(
            Latitude: lehi.Latitude, Longitude: lehi.Longitude, RadiusMiles: 25, Region: null,
            Query: "software engineer", Source: "all", Sector: null, Sort: "median", Page: 1, PageSize: 20), CancellationToken.None);

        Assert.Equal(2, res.TotalMatches);
        Assert.Equal(1, res.TotalCompanies);
        Assert.Equal(22, res.TotalFilings);
        Assert.Equal(157500m, res.OverallMedianUsd);
        Assert.Equal("Senior Software Engineer", res.Items[0].Title);
        Assert.Equal("Software Engineer II", res.Items[1].Title);
        Assert.Contains("Product Manager", res.TopTitles);
    }
}
