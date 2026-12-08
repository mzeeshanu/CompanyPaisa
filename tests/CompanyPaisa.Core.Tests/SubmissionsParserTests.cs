using CompanyPaisa.Importer.Sec;

namespace CompanyPaisa.Core.Tests;

public class SubmissionsParserTests
{
    [Fact]
    public void A_foreign_address_with_an_empty_state_takes_the_country_code()
    {
        // Royal Bank of Canada as the SEC gave it on 2026-12-07: stateOrCountry "", the province in countryCode.
        const string json = """
            { "name": "ROYAL BANK OF CANADA", "tickers": ["RY"], "exchanges": ["NYSE"],
              "addresses": { "business": { "street1": "ROYAL BANK PLAZA", "street2": "200 BAY STREET", "city": "TORONTO",
                "stateOrCountry": "", "zipCode": "M5J 2J5", "stateOrCountryDescription": "", "isForeignLocation": 1,
                "country": "Ontario, Canada", "countryCode": "A6" } },
              "filings": { "recent": { "accessionNumber": [], "form": [], "filingDate": [], "reportDate": [], "primaryDocument": [] } } }
            """;

        var address = SubmissionsParser.Parse(1000275, json).Company.BusinessAddress!;

        Assert.Equal(("TORONTO", "A6", "M5J 2J5"), (address.City, address.State, address.Zip));
    }
}
