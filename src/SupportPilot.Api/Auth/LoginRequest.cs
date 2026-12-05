using System.ComponentModel.DataAnnotations;

namespace SupportPilot.Api.Auth;

public sealed record LoginRequest(
    [property: Required, EmailAddress, StringLength(320)] string Email,
    [property: Required, StringLength(128)] string Password);
