using CompanyPaisa.Contracts;
using CompanyPaisa.Core.Domain;
using CompanyPaisa.Core.Features.PayMix;
using CompanyPaisa.Core.Services;

namespace CompanyPaisa.Core.Tests;

/// <summary>Executive pay in cash and in shares, by place (CP-202).</summary>
public class PayMixTests
{
    private readonly FakeRepository _repo = new();

    private void Company(string ticker, string city = "Lehi", string state = "UT", string sector = "Tech", string currency = "USD", double lat = 40)
    {
        _repo.Companies.Add(new Company { CompanyId = ticker, Name = ticker + " Inc", Ticker = ticker, Exchange = "NYSE", Sector = sector, Currency = currency });
        _repo.Locations.Add(new CompanyLocation { LocationId = ticker, CompanyId = ticker, Type = LocationType.Headquarters, Label = "HQ", City = city, State = state, Point = new GeoPoint(lat, -111) });
    }

    private void Pay(string person, string company, decimal salary, decimal shares = 0, decimal options = 0, decimal incentive = 0, decimal other = 0, int year = 2025, string title = "Officer", bool split = true, decimal? vested = null, decimal? used = null) =>
        _repo.Executives.Add(new ExecutiveCompensation
        {
            CompanyId = company, PersonId = person, ExecutiveName = "Person " + person, Title = title, Year = year,
            Salary = salary, StockAwards = shares + options, Other = incentive + other, Total = salary + shares + options + incentive + other,
            CashIncentive = split ? incentive : null, PensionGrowth = split ? 0 : null, OptionAwards = split ? options : null,
            StockVested = vested, OptionsExercised = used
        });

    private Task<PayMixResponse> Ask(GetPayMixQuery q) => new GetPayMixHandler(
        new PayMixIndex(_repo, new CurrencyConverter(Opt.Monitor(new CurrencyOptions { UsdPer = new() { ["USD"] = 1, ["GBP"] = 1.25m } }))),
        new FakePlaces(), new HaversineDistanceCalculator()).HandleAsync(q, default);

    private sealed class FakePlaces : Core.Abstractions.IGeoLocator
    {
        public Task<GeoLookupResult?> LookupAsync(string query, CancellationToken ct = default) => Task.FromResult<GeoLookupResult?>(query switch
        {
            "84043" => new(query, "Lehi", "UT", "84043", new GeoPoint(40, -111)),
            "Lehi, UT" => new(query, "Lehi", "UT", null, new GeoPoint(40, -111)),
            _ => null
        });
    }

    [Fact]
    public async Task Cash_incentives_are_cash_and_options_are_told_apart_from_shares()
    {
        Company("A");
        Pay("1", "A", salary: 100, shares: 200, options: 50, incentive: 30, other: 20);

        var mix = (await Ask(new())).Everyone;

        Assert.Equal(new PayMixDto(100, 30, 200, 50, 20), mix);
        Assert.Equal((130m, 250m, 400m), (mix.Cash, mix.Equity, mix.Total));
    }

    [Fact]
    public async Task The_typical_executive_is_the_middle_fifth_so_one_giant_award_does_not_decide_it()
    {
        Company("A");
        for (var i = 1; i <= 9; i++) Pay($"{i}", "A", salary: i * 100);
        Pay("giant", "A", salary: 1, shares: 200_000_000);

        var mix = await Ask(new("utah"));

        Assert.Equal((550m, 0m, 2), (mix.Typical!.Salary, mix.Typical.Shares, mix.TypicalPeople));   // the 5th and 6th of ten
        Assert.Equal((1, 4_500m), (mix.Largest, mix.EveryoneElse!.Total));
        Assert.Equal("giant", mix.HighestPaid[0].PersonId);
    }

    [Fact]
    public async Task Received_stands_beside_promised_and_never_changes_the_pay()
    {
        Company("A", currency: "GBP");
        Pay("1", "A", 100, shares: 400, vested: 800, used: 0);
        Pay("2", "A", 100, shares: 100, vested: 40, used: 40);
        Pay("3", "A", 100, shares: 200, vested: 0, used: 0);
        Pay("half", "A", 100, shares: 999, vested: 5);          // the options couldn't be read: not everything they received
        Pay("none", "A", 100, shares: 999);

        var mix = await Ask(new("utah"));

        Assert.Equal((5, 3), (mix.People, mix.Received!.People));
        Assert.Equal((250m, 100m, 1), (mix.Received.Promised, mix.Received.Received, mix.Received.ReceivedMore));   // pounds in dollars, middle of three
        Assert.Equal([("1", new PayReceivedDto(1000, 0)), ("2", new PayReceivedDto(50, 50))], mix.Received.Most.Select(p => (p.PersonId, p.Received!)));
        Assert.Equal(5 * 125 + 500 + 125 + 250 + 2 * 1249, mix.Everyone.Total);   // the pay as it was, received or not

        Company("B", state: "TX");
        Pay("b", "B", 100);
        Assert.Null((await Ask(new("texas"))).Received);
    }

    [Fact]
    public async Task Pay_that_is_not_split_is_left_out_and_counted_not_shown_as_no_shares()
    {
        Company("A");
        Pay("1", "A", 100, split: false);

        var mix = await Ask(new("utah"));

        Assert.Equal((0, 1), (mix.People, mix.LeftOut));
        Assert.Null(mix.Typical);
        var person = await Ask(new(Person: "1"));
        Assert.Equal((0, 1, "A"), (person.People, person.LeftOut, person.Scope.Company!.Ticker));
    }

    [Fact]
    public async Task Someone_two_companies_report_counts_once_and_only_in_their_latest_year()
    {
        Company("PARENT");
        Company("UNIT");
        Pay("1", "PARENT", 100, year: 2024);
        foreach (var c in new[] { "UNIT", "PARENT" }) Pay("1", c, 500);
        Pay("old", "PARENT", 900, year: 2022);

        var mix = await Ask(new());

        Assert.Equal((1, 500m), (mix.People, mix.Everyone.Total));
        Assert.Equal("PARENT", mix.HighestPaid[0].Company.Ticker);
        Assert.Equal(1, (await Ask(new(Company: "unit"))).People);   // the subsidiary's own page still has them
    }

    [Fact]
    public async Task A_place_is_where_the_head_office_is()
    {
        Company("NEAR");
        Company("FAR", "Reno", "NV", lat: 41);   // about 69 miles north
        _repo.AddLocation("FAR", LocationType.Office, 40, -111);
        Pay("n", "NEAR", 100);
        Pay("f", "FAR", 300);

        Assert.Equal(1, (await Ask(new("utah"))).People);
        Assert.Equal(1, (await Ask(new("Lehi, UT"))).People);
        foreach (var q in new GetPayMixQuery[] { new("utah"), new("Lehi, UT"), new("84043"), new(Company: "NEAR"), new(Person: "n") })
            Assert.Equal(("US", "UT"), ((await Ask(q)).Scope.Country, (await Ask(q)).Scope.StateCode));
        Assert.Equal(("US", null), ((await Ask(new())).Scope.Country, (await Ask(new())).Scope.StateCode));
        Assert.Equal(("CA", null), ((await Ask(new("ontario"))).Scope.Country, (await Ask(new("ontario"))).Scope.StateCode));
        var zip = await Ask(new("84043"));
        Assert.Equal(("within 25 miles of 84043", 1), (zip.Scope.InSentence, zip.People));
        var wide = await Ask(new("84043", RadiusMiles: 100));
        Assert.Equal(["NEAR", "FAR"], wide.Nearby.Select(n => n.Company.Ticker));
        Assert.Equal(2, wide.People);
    }

    [Fact]
    public async Task States_are_compared_only_with_enough_companies_but_the_one_asked_for_is_always_there()
    {
        for (var i = 0; i < 5; i++) { Company($"T{i}", "Austin", "TX"); Pay($"t{i}", $"T{i}", 100, shares: 300); }
        Company("N", "Reno", "NV");
        Pay("n", "N", 100);
        Company("A");
        Pay("a", "A", 100, shares: 100);

        Assert.Equal([("Texas", 5, false), ("Utah", 1, true)], (await Ask(new("utah"))).Places.Select(p => (p.Name, p.Companies, p.IsThis)));
        Assert.Equal(["Texas"], (await Ask(new())).Places.Select(p => p.Name));
        Assert.Equal(["Austin, TX", "Lehi, UT"], (await Ask(new("Lehi, UT"))).Places.Select(p => p.Name));
        var person = await Ask(new(Person: "t1"));
        Assert.Equal(("Texas", new PayMixDto(100, 0, 300, 0, 0)), (person.Scope.State!.Name, person.Scope.State.Typical));
        Assert.Null((await Ask(new(Company: "A"))).Scope.State!.Typical);
    }

    [Fact]
    public async Task Filters_narrow_people_and_other_currencies_become_dollars()
    {
        Company("A");
        Company("B", sector: "Health");
        Company("UK1", "London", "UK", currency: "GBP");
        Pay("ceo", "A", 100, title: "Chief Executive Officer");
        Pay("cfo", "A", 100, title: "Chief Financial Officer");
        Pay("b", "B", 100);
        Pay("uk", "UK1", 100);

        Assert.Equal("ceo", Assert.Single((await Ask(new(Role: ExecutiveRole.Ceo))).HighestPaid).PersonId);
        Assert.Equal("b", Assert.Single((await Ask(new(Sector: "health"))).HighestPaid).PersonId);
        Assert.Equal(125, (await Ask(new("uk"))).Everyone.Salary);
    }

    [Fact]
    public async Task Unknown_places_companies_and_people_are_not_found_and_only_one_is_asked_for()
    {
        Company("A");
        foreach (var q in new GetPayMixQuery[] { new("Nowhere"), new(Company: "ZZZ"), new(Person: "nobody") })
            await Assert.ThrowsAsync<NotFoundException>(() => Ask(q));
        Assert.NotEmpty(new GetPayMixValidator().Validate(new("utah", Company: "A")));
        Assert.NotEmpty(new GetPayMixValidator().Validate(new("utah", RadiusMiles: 500)));
        Assert.Empty(new GetPayMixValidator().Validate(new()));
    }
}
