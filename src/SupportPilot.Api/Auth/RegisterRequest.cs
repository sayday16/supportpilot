using System.ComponentModel.DataAnnotations;

namespace SupportPilot.Api.Auth;

public sealed record RegisterRequest(
    [property: Required, StringLength(200)] string TenantName,
    [property: Required, EmailAddress, StringLength(320)] string Email,
    [property: Required, StringLength(128, MinimumLength = 8)] string Password);
