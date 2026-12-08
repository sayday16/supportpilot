using System.Security.Claims;
using SupportPilot.Api.RateLimiting;
using SupportPilot.Infrastructure.Auth;

namespace SupportPilot.Api.Auth;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Auth");

        group.MapPost("/register", RegisterAsync)
            .RequireRateLimiting(RateLimitPolicies.Auth)
            .Produces<RegisterResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/login", LoginAsync)
            .RequireRateLimiting(RateLimitPolicies.Auth)
            .Produces<AuthResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("/refresh", RefreshAsync)
            .RequireRateLimiting(RateLimitPolicies.Auth)
            .Produces<AuthResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("/logout", LogoutAsync)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem();

        group.MapGet("/me", GetCurrentUser)
            .RequireAuthorization()
            .Produces<CurrentUserResponse>();

        return app;
    }

    private static async Task<IResult> RegisterAsync(
        RegisterRequest request,
        AuthService authService,
        CancellationToken cancellationToken)
    {
        var result = await authService.RegisterAsync(request.TenantName, request.Email, request.Password, cancellationToken);
        if (result.EmailTaken)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Email is already registered.");
        }

        return Results.Created((string?)null, new RegisterResponse(result.TenantId, result.UserId));
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request,
        AuthService authService,
        CancellationToken cancellationToken)
    {
        var tokens = await authService.LoginAsync(request.Email, request.Password, cancellationToken);
        if (tokens is null)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Invalid email or password.");
        }

        return Results.Ok(AuthResponse.From(tokens));
    }

    private static async Task<IResult> RefreshAsync(
        RefreshRequest request,
        AuthService authService,
        CancellationToken cancellationToken)
    {
        var tokens = await authService.RefreshAsync(request.RefreshToken, cancellationToken);
        if (tokens is null)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Invalid refresh token.");
        }

        return Results.Ok(AuthResponse.From(tokens));
    }

    private static async Task<IResult> LogoutAsync(
        RefreshRequest request,
        AuthService authService,
        CancellationToken cancellationToken)
    {
        await authService.RevokeAsync(request.RefreshToken, cancellationToken);
        return Results.NoContent();
    }

    private static CurrentUserResponse GetCurrentUser(ClaimsPrincipal user) => new(
        user.FindFirstValue(AuthClaims.UserId),
        user.FindFirstValue(AuthClaims.TenantId),
        user.FindFirstValue(AuthClaims.Email),
        user.FindFirstValue(AuthClaims.Role));
}
