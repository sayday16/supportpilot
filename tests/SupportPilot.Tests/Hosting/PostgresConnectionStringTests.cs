using Npgsql;
using SupportPilot.Api.Hosting;

namespace SupportPilot.Tests.Hosting;

public sealed class PostgresConnectionStringTests
{
    [Fact]
    public void Keyword_connection_string_is_returned_unchanged()
    {
        const string value = "Host=db;Database=supportpilot;Username=app;Password=secret";

        Assert.Equal(value, PostgresConnectionString.Normalize(value));
    }

    [Theory]
    [InlineData("postgresql")]
    [InlineData("postgres")]
    public void Url_is_converted_to_keyword_form(string scheme)
    {
        var value = $"{scheme}://app_user:p%40ss@ep-cool-name.eu-central-1.aws.neon.tech/neondb?sslmode=require&channel_binding=require";

        var builder = new NpgsqlConnectionStringBuilder(PostgresConnectionString.Normalize(value));

        Assert.Equal("ep-cool-name.eu-central-1.aws.neon.tech", builder.Host);
        Assert.Equal(5432, builder.Port);
        Assert.Equal("neondb", builder.Database);
        Assert.Equal("app_user", builder.Username);
        Assert.Equal("p@ss", builder.Password);
        Assert.Equal(SslMode.Require, builder.SslMode);
        Assert.Equal(ChannelBinding.Require, builder.ChannelBinding);
    }

    [Fact]
    public void Url_keeps_explicit_port_and_verify_full_mode()
    {
        var value = "postgresql://app:secret@localhost:5433/supportpilot?sslmode=verify-full";

        var builder = new NpgsqlConnectionStringBuilder(PostgresConnectionString.Normalize(value));

        Assert.Equal(5433, builder.Port);
        Assert.Equal(SslMode.VerifyFull, builder.SslMode);
    }
}
