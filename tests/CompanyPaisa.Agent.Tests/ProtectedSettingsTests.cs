using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace CompanyPaisa.Agent.Tests;

/// <summary>The agent's keys are encrypted in its settings file, and still work (CP-171).</summary>
public sealed class ProtectedSettingsTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("protected-settings").FullName;
    private string File_ => Path.Combine(_folder, ProtectedSettings.FileName);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    /// <summary>Stands in for Windows, so these run on Linux too. Another name is another account or PC.</summary>
    private sealed class Account(string name) : ISecretProtector
    {
        public string Protect(string secret) => name + "|" + Convert.ToHexString(System.Text.Encoding.UTF8.GetBytes(secret));
        public string Unprotect(string text) => text.StartsWith(name + "|", StringComparison.Ordinal)
            ? System.Text.Encoding.UTF8.GetString(Convert.FromHexString(text[(name.Length + 1)..]))
            : throw new CryptographicException("Not this account's.");
    }

    private sealed class Broken : ISecretProtector
    {
        public string Protect(string secret) => "something";
        public string Unprotect(string text) => "something else";
    }

    private static ProtectedSettings Settings(ISecretProtector? protector) => new(protector, NullLogger<ProtectedSettings>.Instance);

    private const string Plain = """
        { "Agent": { "AgentId": "pc", "SigningKey": "key+/=", "CfAccessClientId": "id", "CfAccessClientSecret": "hush", "HeartbeatIntervalSeconds": 30 },
          "Logging": { "LogLevel": { "Default": "Debug" } } }
        """;

    /// <summary>What the agent gets from the file when it starts.</summary>
    private AgentOptions Load(ISecretProtector? protector)
    {
        var options = new AgentOptions();
        new ConfigurationBuilder().AddJsonFile(File_).Build().GetSection(AgentOptions.SectionName).Bind(options);
        Settings(protector).PostConfigure(null, options);
        return options;
    }

    [Fact]
    public void Plain_keys_are_encrypted_and_still_read_the_same()
    {
        File.WriteAllText(File_, Plain);
        var before = Load(new Account("me"));
        Settings(new Account("me")).Protect(File_);

        var text = File.ReadAllText(File_);
        Assert.DoesNotContain("key+/=", text);
        Assert.DoesNotContain("hush", text);
        var after = Load(new Account("me"));
        Assert.Equal(("key+/=", "hush"), (before.SigningKey, before.CfAccessClientSecret));
        Assert.Equal(("key+/=", "hush"), (after.SigningKey, after.CfAccessClientSecret));
    }

    [Fact]
    public void Every_other_setting_stays()
    {
        File.WriteAllText(File_, Plain);
        Settings(new Account("me")).Protect(File_);

        var root = JsonDocument.Parse(File.ReadAllText(File_)).RootElement;
        var options = Load(new Account("me"));
        Assert.Equal(("pc", "id", 30), (options.AgentId, options.CfAccessClientId, options.HeartbeatIntervalSeconds));
        Assert.Equal("Debug", root.GetProperty("Logging").GetProperty("LogLevel").GetProperty("Default").GetString());
        Assert.Equal([File_], Directory.GetFiles(_folder));
    }

    [Fact]
    public void An_encrypted_file_is_left_alone_and_a_new_plain_key_is_encrypted_next_to_it()
    {
        File.WriteAllText(File_, Plain);
        var settings = Settings(new Account("me"));
        settings.Protect(File_);
        var first = File.ReadAllText(File_);
        settings.Protect(File_);
        Assert.Equal(first, File.ReadAllText(File_));

        var saved = JsonDocument.Parse(first).RootElement.GetProperty("Agent").GetProperty("SigningKey").GetString()!;
        File.WriteAllText(File_, first.Replace(JsonEncodedText.Encode(saved).ToString(), "new-key"));
        settings.Protect(File_);
        Assert.DoesNotContain("new-key", File.ReadAllText(File_));
        var options = Load(new Account("me"));
        Assert.Equal(("new-key", "hush"), (options.SigningKey, options.CfAccessClientSecret));
    }

    [Fact]
    public void A_file_copied_from_another_PC_gives_no_keys()
    {
        File.WriteAllText(File_, Plain);
        Settings(new Account("me")).Protect(File_);
        foreach (var other in new ISecretProtector?[] { new Account("someone else"), null })
        {
            var options = Load(other);
            Assert.Equal(("", ""), (options.SigningKey, options.CfAccessClientSecret));
            Assert.Equal("pc", options.AgentId);
        }
    }

    [Fact]
    public void Keys_that_could_not_be_read_back_are_not_replaced()
    {
        File.WriteAllText(File_, Plain);
        Settings(new Broken()).Protect(File_);
        Assert.Equal(Plain, File.ReadAllText(File_));
    }

    [Theory]
    [InlineData("""{ "Agent": { "SigningKey": "", "Name": "x" } }""")]
    [InlineData("""{ "Other": {} }""")]
    [InlineData("""{ "Agent": { """)]
    public void A_file_without_keys_or_that_is_damaged_is_left_alone(string text)
    {
        File.WriteAllText(File_, text);
        Settings(new Account("me")).Protect(File_);
        Assert.Equal(text, File.ReadAllText(File_));
    }

    [Fact]
    public void Without_a_settings_file_nothing_happens()
    {
        Settings(new Account("me")).Protect(File_);
        Assert.Empty(Directory.GetFiles(_folder));
    }

    [Fact]
    public void Windows_encrypts_and_gives_back_the_key()
    {
        if (!OperatingSystem.IsWindows()) return;   // GitHub runs the tests on Linux
        ISecretProtector windows = new WindowsSecretProtector();
        var text = windows.Protect("key+/=");
        Assert.DoesNotContain("key+/=", text);
        Assert.Equal("key+/=", windows.Unprotect(text));
        Assert.ThrowsAny<CryptographicException>(() => windows.Unprotect("AAAA" + text[4..]));
        Assert.ThrowsAny<CryptographicException>(() => windows.Unprotect("not base 64!"));
    }
}
