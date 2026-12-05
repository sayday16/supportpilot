using System.Security.Claims;
using SupportPilot.Infrastructure.Auth;

namespace SupportPilot.Api.Auth;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Auth");

        group.MapPost("/register", RegisterAsync)
            .Produces<RegisterResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/login", LoginAsync)
            .Produces<LoginResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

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
        var token = await authService.LoginAsync(request.Email, request.Password, cancellationToken);
        if (token is null)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Invalid email or password.");
        }

        return Results.Ok(new LoginResponse(token.Token, token.ExpiresAt));
    }

    private static CurrentUserResponse GetCurrentUser(ClaimsPrincipal user) => new(
        user.FindFirstValue(AuthClaims.UserId),
        user.FindFirstValue(AuthClaims.TenantId),
        user.FindFirstValue(AuthClaims.Email),
        user.FindFirstValue(AuthClaims.Role));
}
