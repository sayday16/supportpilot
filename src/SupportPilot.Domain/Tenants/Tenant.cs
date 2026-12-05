namespace SupportPilot.Domain.Tenants;

public sealed class Tenant
{
    private Tenant()
    {
        Name = string.Empty;
    }

    public Tenant(string name, DateTimeOffset createdAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        Id = Guid.CreateVersion7();
        Name = name.Trim();
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
}
