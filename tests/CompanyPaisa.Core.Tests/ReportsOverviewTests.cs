using CompanyPaisa.Core.Features.Reports;
using Xunit;

namespace CompanyPaisa.Core.Tests;

public sealed class ReportsOverviewTests
{
    [Fact]
    public void MatchClosestCountry_MatchesNearestWorldBankGdp()
    {
        var mega = GetReportsOverviewHandler.MatchClosestCountry(4_700_000_000_000m);
        Assert.Equal("Germany", mega.Country);

        var mid = GetReportsOverviewHandler.MatchClosestCountry(670_000_000_000m);
        Assert.Equal("Belgium", mid.Country);

        var small = GetReportsOverviewHandler.MatchClosestCountry(32_000_000_000m);
        Assert.Equal("Iceland", small.Country);
    }
}
