namespace CompanyPaisa.Ingestion.Tests;

public class ConnectionCodeTests
{
    private static readonly ConnectionCode Full = new("https://console.test", "zee-laptop", "key_-1", "id", "hush");

    [Fact]
    public void What_goes_in_comes_out_also_with_line_breaks_from_copying()
    {
        var text = Full.Encode();
        Assert.Equal(Full, ConnectionCode.Parse(text));
        Assert.Equal(Full, ConnectionCode.Parse($"  {text[..20]}\r\n{text[20..]} \n"));
    }

    [Fact]
    public void A_damaged_or_partial_code_is_refused_without_repeating_it()
    {
        var text = Full.Encode();
        foreach (var wrong in new[] { "", "hello", "cp1.", text[..^3], text[..30], text.Replace("cp1.", "cp1.A"), text + "x" })
        {
            var message = Assert.Throws<FormatException>(() => ConnectionCode.Parse(wrong)).Message;
            Assert.DoesNotContain(text[10..25], message);
        }
    }

    [Theory]
    [InlineData("https://console.test", true)]
    [InlineData("http://localhost:5203", true)]
    [InlineData("http://console.test", false)]
    [InlineData("file:///c:/x", false)]
    [InlineData("", false)]
    public void The_key_never_goes_over_plain_http_to_another_computer(string address, bool allowed)
    {
        var text = (Full with { Address = address }).Encode();
        if (allowed) Assert.Equal(address, ConnectionCode.Parse(text).Address);
        else Assert.Throws<FormatException>(() => ConnectionCode.Parse(text));
    }

    [Fact]
    public void Written_out_it_shows_no_secret()
    {
        Assert.DoesNotContain("key_-1", Full.ToString());
        Assert.DoesNotContain("hush", Full.ToString());
    }
}
