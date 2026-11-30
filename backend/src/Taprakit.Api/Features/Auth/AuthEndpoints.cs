using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Taprakit.Api.Features.Auth;

public sealed record MeResponse(string Email, string? Name, Uri? Picture);

internal sealed class LoginEndpoint : IEndpoint
{
    public void Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/auth/login", Handle)
            .WithTags("Auth")
            .WithName("Login")
            .WithSummary("Starts Google sign-in, then returns to the admin page");

    private static async Task<Results<ChallengeHttpResult, ProblemHttpResult>> Handle(
        string? returnUrl, IOptions<OwnerOptions> owner, IAuthenticationSchemeProvider schemes)
    {
        if (await schemes.GetSchemeAsync(AuthSchemes.Google) is null)
            return Problems.RuleBroken("auth.google-not-configured",
                "Google sign-in is not set up. Set Authentication:Google:ClientId and ClientSecret in user secrets.");

        return TypedResults.Challenge(
            new AuthenticationProperties { RedirectUri = owner.Value.FrontendUrl(returnUrl) },
            [AuthSchemes.Google]);
    }
}

internal sealed class LogoutEndpoint : IEndpoint
{
    public void Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/auth/logout", HandleAsync)
            .RequireOwner()
            .WithTags("Auth")
            .WithName("Logout")
            .WithSummary("Ends the admin session");

    private static async Task<NoContent> HandleAsync(HttpContext http, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return TypedResults.NoContent();
    }
}

internal sealed class MeEndpoint : IEndpoint
{
    public void Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/auth/me", Handle)
            .RequireOwner()
            .WithTags("Auth")
            .WithName("GetMe")
            .WithSummary("The signed-in owner. 401 when signed out");

    private static Ok<MeResponse> Handle(ClaimsPrincipal user) =>
        TypedResults.Ok(new MeResponse(
            user.FindFirstValue(ClaimTypes.Email)!,
            user.FindFirstValue(ClaimTypes.Name),
            Uri.TryCreate(user.FindFirstValue("picture"), UriKind.Absolute, out var picture) ? picture : null));
}
