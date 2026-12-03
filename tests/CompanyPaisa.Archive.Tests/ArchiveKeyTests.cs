namespace CompanyPaisa.Archive.Tests;

public class ArchiveKeyTests
{
    [Theory]
    [InlineData("sec/cik/0000320193/filings/0000320193-25-000079/aapl-20250927.htm")]
    [InlineData("sec/bulk/2026-12-02/companyfacts.zip")]
    public void Accepts_plain_relative_paths(string path) => Assert.Equal(path, new ArchiveKey(path).Path);

    [Theory]
    [InlineData("")]
    [InlineData("a//b")]
    [InlineData("../x")]
    [InlineData("a/./b")]
    [InlineData("/rooted")]
    [InlineData("C:/x")]
    [InlineData("a\\b")]
    [InlineData("a/b c")]
    public void Refuses_anything_else(string path) => Assert.ThrowsAny<ArgumentException>(() => new ArchiveKey(path));

    [Theory]
    [InlineData("R2.htm", "R2.htm")]
    [InlineData("a b(1).htm", "a_b_1_.htm")]
    [InlineData("..", "_")]
    public void Source_file_names_are_made_safe(string name, string expected) => Assert.Equal(expected, ArchiveKey.SafeSegment(name));
}
