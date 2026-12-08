using System.ComponentModel.DataAnnotations;

namespace SupportPilot.Api.SiteKeys;

public sealed record UpdateOriginsRequest(
    [property: Required] IReadOnlyList<string> AllowedOrigins);
