using SupportPilot.Domain.SiteKeys;

namespace SupportPilot.Tests.SiteKeys;

public sealed class SiteOriginTests
{
    [Theory]
    [InlineData("https://shop.example.com", "https://shop.example.com")]
    [InlineData("https://Shop.Example.com/", "https://shop.example.com")]
    [InlineData("https://shop.example.com:443", "https://shop.example.com")]
    [InlineData("http://localhost:5173", "http://localhost:5173")]
    [InlineData("  http://127.0.0.1:8080  ", "http://127.0.0.1:8080")]
    public void Normalizes_valid_origins(string value, string expected)
    {
        Assert.Equal(expected, SiteOrigin.Normalize(value));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("shop.example.com")]
    [InlineData("ftp://shop.example.com")]
    [InlineData("https://shop.example.com/page")]
    [InlineData("https://shop.example.com?x=1")]
    [InlineData("https://user:pass@shop.example.com")]
    [InlineData("null")]
    public void Rejects_invalid_origins(string? value)
    {
        Assert.Null(SiteOrigin.Normalize(value));
    }

    [Fact]
    public void Site_key_allows_only_listed_origins_while_active()
    {
        var siteKey = new SiteKey(Guid.NewGuid(), "Main site", "pk_test", ["https://shop.example.com"], DateTimeOffset.UtcNow);

        Assert.True(siteKey.AllowsOrigin("https://shop.example.com"));
        Assert.False(siteKey.AllowsOrigin("https://evil.example.com"));
        Assert.False(siteKey.AllowsOrigin("http://shop.example.com"));
        Assert.False(siteKey.AllowsOrigin(null));

        siteKey.Revoke(DateTimeOffset.UtcNow);

        Assert.False(siteKey.AllowsOrigin("https://shop.example.com"));
    }
}
