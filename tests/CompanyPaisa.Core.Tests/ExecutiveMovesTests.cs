using CompanyPaisa.Contracts;
using CompanyPaisa.Core.Domain;
using CompanyPaisa.Core.Features.ExecutiveMoves;

namespace CompanyPaisa.Core.Tests;

/// <summary>Who counts as having left after a short stay, and which companies count as having a new leadership team.</summary>
public class ExecutiveMovesTests
{
    private static readonly string[] Tickers = ["AAA", "BBB", "CCC", "DDD"];

    private static FakeRepository Repo()
    {
        var repo = new FakeRepository();
        foreach (var t in Tickers) repo.Add(t, t == "CCC" ? "Health" : "Tech", LocationType.Headquarters, 40, -111, 1_000m);
        // Someone else at every company, so each has pay on record from 2019 to 2025.
        foreach (var t in Tickers) repo.Pay("stays-" + t, t, "General Counsel", 2019, 2025, 100);
        return repo;
    }

    private static JoiningDate Joined(string person, string company, int year, DateOnly? on = null) =>
        new() { PersonId = person, CompanyId = company, Year = year, On = on, Evidence = "joined", SourceFiling = "https://www.sec.gov/Archives/edgar/data/1/p.htm" };

    private static NewExecutive Hire(string company, string name, DateOnly on, HireOrigin origin = HireOrigin.Outside, string title = "Chief Financial Officer", string? person = null, string? previous = null) => new()
    {
        CompanyId = company, PersonId = person, Name = name, Title = title, AnnouncedOn = on, StartsOn = on, Origin = origin, PreviousEmployer = previous,
        SourceFiling = "https://www.sec.gov/Archives/edgar/data/1/8k.htm", Package = [new PackageItem(PackageItemKind.Salary, 500_000, "Salary")]
    };

    private static Task<ShortStaysResponse> Stays(FakeRepository repo, int years = 2, ExecutiveRole? role = null, string? sector = null) =>
        new GetShortStaysHandler(new MovesIndex(repo)).HandleAsync(new GetShortStaysQuery(years, role, sector), default);

    private static Task<NewTeamsResponse> Teams(FakeRepository repo, int months = 12) =>
        new GetNewTeamsHandler(new MovesIndex(repo)).HandleAsync(new GetNewTeamsQuery(months), default);

    [Fact]
    public async Task A_short_stay_ends_with_a_move_to_another_listed_company()
    {
        var repo = Repo().Pay("P", "AAA", "Chief Financial Officer", 2022, 2023, 100).Pay("P", "BBB", "Chief Financial Officer", 2024, 2025, 100);
        repo.JoiningDates.Add(Joined("P", "AAA", 2022, new(2022, 3, 1)));

        var person = Assert.Single((await Stays(repo)).People);

        Assert.Equal(["AAA", "BBB"], person.Stays.Select(s => s.Company.Ticker));
        Assert.Equal(("AAA", 2, true), (person.Shortest.Company.Ticker, person.Shortest.Years, person.Shortest.IsShort));
        Assert.Null(person.Stays[1].ToYear);   // still there
        Assert.Empty((await Stays(repo, years: 1)).People);
    }

    [Fact]
    public async Task The_first_year_on_the_pay_table_is_not_taken_for_the_year_they_joined()
    {
        // Listed at AAA only in 2022–23, but nothing says when they came: they may have worked there for twenty years.
        var repo = Repo().Pay("P", "AAA", "Chief Medical Officer", 2022, 2023, 100).Pay("P", "BBB", "Chief Executive Officer", 2024, 2025, 100);
        Assert.Empty((await Stays(repo, years: 3)).People);

        repo.JoiningDates.Add(Joined("P", "AAA", 1998));
        Assert.Empty((await Stays(repo, years: 3)).People);
    }

    [Fact]
    public async Task Coming_straight_from_another_listed_company_shows_when_they_joined()
    {
        var repo = Repo().Pay("P", "AAA", "CFO", 2019, 2022, 100).Pay("P", "BBB", "CFO", 2023, 2023, 100).Pay("P", "CCC", "CFO", 2024, 2025, 100);

        var person = Assert.Single((await Stays(repo)).People);

        Assert.Equal("BBB", person.Shortest.Company.Ticker);
        Assert.False(person.Stays[0].StartKnown);
    }

    [Fact]
    public async Task Announced_dates_give_the_length_in_months()
    {
        var repo = Repo();
        repo.Appointments.Add(Hire("AAA", "Pat", new(2026, 1, 19), person: "P"));
        repo.Appointments.Add(Hire("BBB", "Pat", new(2026, 11, 18), person: "P"));

        var person = Assert.Single((await Stays(repo, years: 1)).People);

        Assert.Equal(10, person.Shortest.Months);
        Assert.Null(person.PersonId);   // no pay reported anywhere yet, so no page to link to
    }

    [Theory]
    [InlineData(2026, 1, 2, 24, true)]     // just within two years
    [InlineData(2026, 3, 1, 26, false)]
    public async Task Two_years_means_24_months_when_dates_are_known(int year, int month, int day, int months, bool isShort)
    {
        var repo = Repo();
        repo.Pay("P", "AAA", "CFO", 2024, 2025, 100).JoiningDates.Add(Joined("P", "AAA", 2024, new(2024, 1, 2)));
        repo.Appointments.Add(Hire("BBB", "Pat", new(year, month, day), person: "P"));

        var stay = Assert.Single((await Stays(repo, years: 3)).People).Shortest;
        Assert.Equal(months, stay.Months);
        Assert.Equal(isShort, (await Stays(repo)).Total == 1);
    }

    [Fact]
    public async Task Someone_who_dropped_off_the_pay_table_may_have_stayed_until_the_next_job()
    {
        // Paid by AAA in 2021 only; the next job is in 2023. They may have been at AAA through 2022.
        var repo = Repo().Pay("P", "AAA", "CFO", 2021, 2021, 100).Pay("P", "BBB", "CFO", 2023, 2025, 100);
        repo.JoiningDates.Add(Joined("P", "AAA", 2021));

        Assert.Empty((await Stays(repo, years: 1)).People);
        Assert.Equal(2, Assert.Single((await Stays(repo)).People).Shortest.Years);
    }

    [Fact]
    public async Task Two_jobs_at_once_long_gaps_and_interim_jobs_are_not_moves()
    {
        var repo = Repo()
            .Pay("Both", "AAA", "CEO", 2021, 2024, 100).Pay("Both", "BBB", "CEO", 2022, 2025, 100)
            .Pay("Gap", "AAA", "CFO", 2020, 2020, 100).Pay("Gap", "BBB", "CFO", 2024, 2025, 100)
            .Pay("Interim", "AAA", "Interim Chief Financial Officer", 2023, 2023, 100).Pay("Interim", "BBB", "CFO", 2024, 2025, 100);
        foreach (var (p, y) in new[] { ("Both", 2021), ("Gap", 2020), ("Interim", 2023) }) repo.JoiningDates.Add(Joined(p, "AAA", y));

        Assert.Empty((await Stays(repo, years: 3)).People);
    }

    [Fact]
    public async Task Former_in_a_report_does_not_mean_they_had_left_by_then()
    {
        // The proxy after they left calls them "former" in each year it lists: 2021 to 2023 were all worked.
        var repo = Repo().Pay("P", "AAA", "Chief Financial Officer", 2021, 2021, 100).Pay("P", "AAA", "Former Chief Financial Officer", 2022, 2023, 100)
            .Pay("P", "BBB", "Chief Financial Officer", 2024, 2025, 100);
        repo.JoiningDates.Add(Joined("P", "AAA", 2021));

        Assert.Empty((await Stays(repo)).People);
        Assert.Equal((3, "Chief Financial Officer"), Assert.Single((await Stays(repo, years: 3)).People).Shortest is var s ? (s.Years, s.Title) : default);

        // Unless a filing shows them starting elsewhere in between: the later pay is severance.
        repo.JoiningDates.Add(Joined("P", "BBB", 2022));
        repo.Pay("P", "BBB", "Chief Financial Officer", 2022, 2023, 100);
        Assert.Equal(2, Assert.Single((await Stays(repo)).People).Shortest.Years);
    }

    [Fact]
    public async Task A_financial_year_ending_in_January_does_not_turn_the_order_of_two_jobs_around()
    {
        // BBB's 2025 ended in January 2025: "Former CRO, 2025" left it in 2024 and then joined AAA, not the other way round.
        var repo = Repo().Pay("P", "AAA", "Chief Business Officer", 2024, 2024, 100).Pay("P", "BBB", "Former Chief Revenue Officer", 2025, 2025, 100);
        repo.JoiningDates.Add(Joined("P", "AAA", 2024));
        Assert.Single((await Stays(repo)).People);

        repo.Companies[1] = repo.Companies[1] with { FiscalYearEnd = "01-31" };
        Assert.Empty((await Stays(repo)).People);
    }

    [Theory]
    [InlineData("01-31", true), InlineData("06-30", true), InlineData("02-29", true)]
    [InlineData("01-02", false), InlineData("12-31", false), InlineData("09-30", false), InlineData(null, false)]
    public void Knows_which_financial_years_run_ahead(string? end, bool ahead) => Assert.Equal(ahead, CareerMoves.YearRunsAhead(end));

    [Fact]
    public async Task Moves_between_companies_that_share_several_people_are_left_out()
    {
        var repo = Repo();
        for (var i = 0; i < RelatedCompanies.SharedPeople; i++)
        {
            repo.Pay("P" + i, "AAA", "CFO", 2022, 2022, 100).Pay("P" + i, "BBB", "CFO", 2023, 2025, 100);
            repo.JoiningDates.Add(Joined("P" + i, "AAA", 2022));
        }
        Assert.Empty((await Stays(repo)).People);

        repo.Executives.RemoveAll(e => e.PersonId == "P0");
        Assert.Equal(2, (await Stays(repo)).Total);
    }

    [Fact]
    public async Task Filters_by_role_and_sector()
    {
        var repo = Repo()
            .Pay("P", "AAA", "Chief Financial Officer", 2023, 2023, 100).Pay("P", "BBB", "Chief Financial Officer", 2024, 2025, 100)
            .Pay("Q", "CCC", "Chief Executive Officer", 2023, 2023, 100).Pay("Q", "DDD", "Chief Executive Officer", 2024, 2025, 100);
        repo.JoiningDates.AddRange([Joined("P", "AAA", 2023), Joined("Q", "CCC", 2023)]);

        Assert.Equal(2, (await Stays(repo)).Total);
        Assert.Equal("Person P", Assert.Single((await Stays(repo, role: ExecutiveRole.Cfo)).People).Name);
        Assert.Equal("Person Q", Assert.Single((await Stays(repo, sector: "health")).People).Name);
    }

    [Fact]
    public async Task A_new_team_is_three_leaders_from_outside_within_the_period()
    {
        var repo = Repo();
        repo.Appointments.AddRange([
            Hire("AAA", "One", new(2025, 9, 1)), Hire("AAA", "Two", new(2026, 1, 10), previous: "Globex"), Hire("AAA", "Three", new(2026, 6, 1)),
            Hire("AAA", "Insider", new(2026, 2, 1), HireOrigin.Promoted),
            Hire("BBB", "Four", new(2026, 1, 1)), Hire("BBB", "Five", new(2026, 1, 1)), Hire("BBB", "Six", new(2026, 1, 1), HireOrigin.Promoted), Hire("BBB", "Seven", new(2026, 1, 1), HireOrigin.Unknown),
            Hire("CCC", "Eight", new(2026, 1, 1)), Hire("CCC", "Nine", new(2026, 1, 1)), Hire("CCC", "Ten", new(2026, 1, 1), title: "Interim CFO"),
        ]);

        var team = Assert.Single((await Teams(repo)).Companies);

        Assert.Equal(("AAA", 3, 9), (team.Company.Ticker, team.Hired, team.Months));
        Assert.Equal(["One", "Two", "Insider", "Three"], team.Leaders.Select(l => l.Name));
        Assert.True(team.Leaders[2].Promoted);
        Assert.Equal("Globex", team.Leaders[1].Previous);
        Assert.Empty((await Teams(repo, months: 6)).Companies);
    }

    [Fact]
    public async Task A_leader_from_a_listed_company_links_to_it()
    {
        var repo = Repo().Pay("P", "BBB", "CFO", 2022, 2024, 100);
        repo.Appointments.AddRange([Hire("AAA", "Pat", new(2025, 6, 1), person: "P", previous: "BBB Inc."), Hire("AAA", "Two", new(2025, 7, 1)), Hire("AAA", "Three", new(2025, 7, 1))]);

        var pat = Assert.Single((await Teams(repo)).Companies).Leaders[0];
        Assert.Equal(("P", "BBB Inc", "BBB"), (pat.PersonId, pat.Previous, pat.PreviousTicker));
    }

    [Fact]
    public void The_reviewed_list_of_related_companies_is_built_in()
    {
        var related = new RelatedCompanies(RelatedCompanies.Listed);
        Assert.True(related.Contains("SOLV", "mmm"));
        Assert.True(related.Contains("DNOW", "MRC Global"));
        Assert.False(related.Contains("AAPL", "MSFT"));
        Assert.Equal(RelatedCompanies.Listed.Count, RelatedCompanies.Listed.Select(p => string.CompareOrdinal(p.A, p.B) < 0 ? p : (p.B, p.A)).Distinct().Count());
    }

    [Fact]
    public void Refuses_lengths_and_periods_it_does_not_offer()
    {
        Assert.Single(new GetShortStaysValidator().Validate(new GetShortStaysQuery(4)));
        Assert.Empty(new GetShortStaysValidator().Validate(new GetShortStaysQuery()));
        Assert.Single(new GetNewTeamsValidator().Validate(new GetNewTeamsQuery(9)));
        Assert.Single(new GetNewTeamsValidator().Validate(new GetNewTeamsQuery(PageSize: 1000)));
        Assert.Single(new GetShortStaysValidator().Validate(new GetShortStaysQuery(Page: 50_000_000)));
    }
}
