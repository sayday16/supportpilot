using Microsoft.AspNetCore.WebUtilities;
using Npgsql;

namespace SupportPilot.Api.Hosting;

public static class PostgresConnectionString
{
    public static string Normalize(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (!value.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
            && !value.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return value;
        }

        var uri = new Uri(value);
        var credentials = uri.UserInfo.Split(':', 2);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(credentials[0]),
        };

        if (credentials.Length > 1)
        {
            builder.Password = Uri.UnescapeDataString(credentials[1]);
        }

        foreach (var (key, values) in QueryHelpers.ParseQuery(uri.Query))
        {
            var setting = values.ToString().Replace("-", string.Empty, StringComparison.Ordinal);
            switch (key.ToUpperInvariant())
            {
                case "SSLMODE":
                    builder.SslMode = Enum.Parse<SslMode>(setting, ignoreCase: true);
                    break;
                case "CHANNEL_BINDING":
                    builder.ChannelBinding = Enum.Parse<ChannelBinding>(setting, ignoreCase: true);
                    break;
            }
        }

        return builder.ConnectionString;
    }
}
