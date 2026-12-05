using System.ComponentModel.DataAnnotations;

namespace SupportPilot.Api.Auth;

public sealed record RefreshRequest([property: Required, StringLength(200)] string RefreshToken);
