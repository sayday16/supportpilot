using System.Net;
using SupportPilot.Infrastructure.Tools;

namespace SupportPilot.Tests.Tools;

public sealed class EndpointPolicyTests
{
    [Theory]
    [InlineData("https://shop.example.com/api/orders")]
    [InlineData("https://8.8.8.8/orders")]
    public void Accepts_public_https_endpoint(string endpoint)
    {
        Assert.Null(EndpointPolicy.Validate(endpoint, allowLocal: false));
    }

    [Theory]
    [InlineData("")]
    [InlineData("orders")]
    [InlineData("ftp://shop.example.com/orders")]
    [InlineData("http://shop.example.com/orders")]
    [InlineData("https://user:pass@shop.example.com/orders")]
    [InlineData("https://shop.example.com/orders?key=1")]
    [InlineData("https://localhost/orders")]
    [InlineData("https://127.0.0.1/orders")]
    [InlineData("https://10.0.0.5/orders")]
    [InlineData("https://192.168.1.1/orders")]
    [InlineData("https://169.254.169.254/latest")]
    [InlineData("https://[::1]/orders")]
    public void Rejects_unsafe_endpoint(string endpoint)
    {
        Assert.NotNull(EndpointPolicy.Validate(endpoint, allowLocal: false));
    }

    [Fact]
    public void Allows_local_http_endpoint_when_enabled()
    {
        Assert.Null(EndpointPolicy.Validate("http://localhost:5271/api/demo-shop/orders", allowLocal: true));
    }

    [Theory]
    [InlineData("8.8.8.8", true)]
    [InlineData("2001:4860:4860::8888", true)]
    [InlineData("127.0.0.1", false)]
    [InlineData("10.1.2.3", false)]
    [InlineData("172.16.0.1", false)]
    [InlineData("172.32.0.1", true)]
    [InlineData("192.168.0.1", false)]
    [InlineData("169.254.169.254", false)]
    [InlineData("100.64.0.1", false)]
    [InlineData("0.0.0.0", false)]
    [InlineData("224.0.0.1", false)]
    [InlineData("::1", false)]
    [InlineData("fe80::1", false)]
    [InlineData("fd00::1", false)]
    [InlineData("::ffff:127.0.0.1", false)]
    public void Detects_public_addresses(string address, bool expected)
    {
        Assert.Equal(expected, EndpointPolicy.IsPublic(IPAddress.Parse(address)));
    }

    [Theory]
    [InlineData("SP-1001", true)]
    [InlineData("12345", true)]
    [InlineData("ab", false)]
    [InlineData("-SP1001", false)]
    [InlineData("SP 1001", false)]
    [InlineData("../admin", false)]
    [InlineData("SP-1001?x=1", false)]
    [InlineData(null, false)]
    public void Validates_order_numbers(string? orderNumber, bool expected)
    {
        Assert.Equal(expected, OrderNumbers.IsValid(orderNumber));
    }
}
