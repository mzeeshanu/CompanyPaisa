using CompanyPaisa.Contracts;
using CompanyPaisa.Importer.Compensation;

namespace CompanyPaisa.Core.Tests;

/// <summary>Where appointed officers came from and when officers joined, on wording taken from real filings.</summary>
public class HireBackgroundTests
{
    private static HireBackground Read(string text, string name, string company) => HireBackgroundReader.Read(
        $"<p>Item 5.02 Departure of Directors or Certain Officers; Appointment of Certain Officers.</p><p>{text}</p><p>Item 9.01 Exhibits.</p><p>SIGNATURES</p>",
        name, company, new DateOnly(2026, 6, 1));

    [Theory]
    [InlineData("Mr. Reagan, age 53, has served as Chief Financial Officer of SharkNinja, Inc., a global product design company, since April 2024.", "Patraic Reagan", "Crocs, Inc.", "SharkNinja, Inc.")]
    [InlineData("She joins the Company from Fruitist, a global blueberry producer, where she served as Chief Accounting Officer.", "", "", "Fruitist")]
    [InlineData("Ms. Kangwankij, age 42, will join Marqeta from Roofstock, where she has served as Chief Financial Officer since January 2025.", "Patti Kangwankij", "Marqeta, Inc.", "Roofstock")]
    [InlineData("Mr. Nightingale has served as the Chief Executive Officer and member of the Board of Directors of Fastly, Inc. from September 2022 to June 2025.", "Todd Nightingale", "Arista Networks, Inc.", "Fastly, Inc.")]
    [InlineData("Mr. Cheung, age 44, most recently was employed by Sysco Corporation as Executive Vice President and Chief Financial Officer.", "Kenny K. Cheung", "McKesson Corp", "Sysco Corporation")]
    public void Hired_from_outside(string text, string name, string company, string employer)
    {
        if (name.Length == 0) (text, name, company) = ("Ms. Jalan, age 45, was appointed Chief Accounting Officer. " + text, "Chandni Jalan", "Kilroy Realty Corp");
        var b = Read(text, name, company);
        Assert.Equal((HireOrigin.Outside, employer), (b.Origin, b.PreviousEmployer));
        Assert.NotNull(b.Evidence);
    }

    [Theory]
    [InlineData("Mr. Deppe, age 46, currently serves as the Company's Vice President of Finance since August 2022. Previously, Mr. Deppe served as Director of Finance at Amazon from October 2015 to April 2022.", "Christopher S. Deppe", "Chewy, Inc.")]
    [InlineData("She joined Inogen in May 2015 and has risen internally to her current role.", "Mary Wright", "Inogen Inc")]
    [InlineData("On July 29, 2026, Roberto Stanichi was promoted to the position of President of Mattel, Inc.", "Roberto Stanichi", "Mattel Inc /De/")]
    [InlineData("Mr. Freier, age 50, has served as our President, Consumer Group since September 2021.", "Jonathan A. Freier", "T-Mobile US, Inc.")]
    public void Already_at_the_company(string text, string name, string company)
    {
        if (!text.Contains(name.Split(' ')[^1])) text = $"Ms. {name.Split(' ')[^1]}, age 50, was appointed Chief Operating Officer. {text}";
        var b = Read(text, name, company);
        Assert.Equal((HireOrigin.Promoted, null), (b.Origin, b.PreviousEmployer));
    }

    [Fact]
    public void Another_persons_job_at_the_company_is_not_theirs()
    {
        var b = Read("Rafe Brown was appointed Chief Financial Officer to succeed Tim Adams, who has served as the Company's Chief Financial Officer since January 2022. " +
                     "Mr. Brown, age 57, served as Chief Financial Officer of SentryOne, Inc., a software company, until March 2026.", "Rafe Brown", "Rapid7, Inc.");
        Assert.Equal((HireOrigin.Outside, "SentryOne, Inc."), (b.Origin, b.PreviousEmployer));
    }

    [Fact]
    public void Says_it_does_not_know_rather_than_guess()
    {
        Assert.Equal(HireOrigin.Unknown, Read("The Board appointed Kirk Tanner as Chief Executive Officer. Mr. Tanner will receive a base salary of $1,300,000.", "Kirk Tanner", "Hershey Co").Origin);
        // Worked here before, left, came back: neither simply hired from outside nor promoted.
        Assert.Equal(HireOrigin.Unknown, Read("Until his appointment, Mr. Castro was a senior advisor. From November 2016 to May 2022, Mr. Castro was the Company's Senior Vice President, Finance and before joining the Company, Mr. Castro was with Citigroup in New York.",
            "Fernando Castro", "Sun Communities Inc").Origin);
    }

    private static ParsedJoining? Joined(string text, string name, string company, int firstPaid) =>
        JoiningDateParser.Find(JoiningDateParser.OneLine($"<p>{text}</p>"), name, company, firstPaid);

    [Theory]
    [InlineData("Aaron Ondrey joined Rocket in March 2024 and is currently our Chief Financial Officer.", "Aaron Ondrey", "Rocket Pharmaceuticals, Inc.", 2024, 2024, 3, 1)]
    [InlineData("Mr. Cheng is our Chief Financial Officer. Prior to joining us as our Chief Financial Officer in March 2024, Mr. Cheng was the CFO for Cenntro Inc., a commercial EV company. He joined the company in 2021 and left in 2023.", "Edmond Cheng", "GCT Semiconductor Holding, Inc.", 2024, 2024, 3, 1)]
    [InlineData("Mr. Lyons joined the company on January 27, 2025 as President.", "Michael P. Lyons", "Fiserv Inc", 2025, 2025, 1, 27)]
    [InlineData("On April 16, 2023, Randy Stone joined the Company.", "Randy Stone", "Avantor, Inc.", 2023, 2023, 4, 16)]
    [InlineData("(6) Mr. Humer commenced employment with us on April 16, 2024. No amounts are reported.", "Kristian Humer", "Foghorn Therapeutics Inc.", 2024, 2024, 4, 16)]
    [InlineData("Mr. Bilotto joined RMR LLC in 2011 and became a vice president in 2017.", "Christopher J. Bilotto", "RMR Group Inc.", 2024, 2011, null, null)]
    [InlineData("Mr. Ha<span>user</span> in connection with his commencement of employment on January 3, 2023.", "Brad Hauser", "Beauty Health Co", 2023, 2023, 1, 3)]
    [InlineData("Ms. Gendron received a cash sign-on bonus of $500,000.", "Teresa S. Gendron", "Markel Group Inc.", 2023, 2023, null, null)]
    public void Finds_when_someone_joined(string text, string name, string company, int firstPaid, int year, int? month, int? day)
    {
        var j = Joined(text, name, company, firstPaid);
        Assert.NotNull(j);
        Assert.Equal((year, month is null ? null : new DateOnly(year, month.Value, day!.Value)), (j.Year, j.On));
    }

    [Theory]
    [InlineData("Mr. Suchinski joined Spirit AeroSystems in 2006 as the Controller.", "Mark J. Suchinski", "Geo Group Inc")]         // another company
    [InlineData("Mr. Lee joined our Board in 2015.", "Sung Lee", "Acme Corp")]                                                       // a board seat
    [InlineData("Dr. Vaishnaw also served in various other roles of increasing responsibility at Alnylam since joining in 2006.", "Akshay Vaishnaw", "Scholar Rock Holding Corp")]
    [InlineData("Mr. Roe served in a number of senior management positions since joining the company in 1996.", "Scott A. Roe", "Tapestry, Inc.")]
    [InlineData("Ms. Lee is our CFO. Mr. Starr joined Azenta on May 15, 2025.", "Sung Lee", "Azenta, Inc.")]                         // another person
    [InlineData("Mr. Johnson and others who were hired after June 30, 2003 have a different plan.", "Shaun M. Johnson", "CMS Energy")] // not a date they came
    [InlineData("Any text at all.", "Michael Quartieri (", "LivaNova PLC")]                                                          // a name with table leftovers
    [InlineData("the employment start date (July 30, 2020) and the remaining option shares", "Gary H. Loeb", "Sangamo Therapeutics, Inc")]
    public void Does_not_take_other_words_for_a_joining_date(string text, string name, string company) =>
        Assert.Null(Joined(text, name, company, 2024));
}
