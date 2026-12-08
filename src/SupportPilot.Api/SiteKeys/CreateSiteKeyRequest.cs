using System.ComponentModel.DataAnnotations;
using SupportPilot.Domain.SiteKeys;

namespace SupportPilot.Api.SiteKeys;

public sealed record CreateSiteKeyRequest(
    [property: Required, StringLength(SiteKey.NameMaxLength)] string Name,
    [property: Required] IReadOnlyList<string> AllowedOrigins);
