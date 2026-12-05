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
}
