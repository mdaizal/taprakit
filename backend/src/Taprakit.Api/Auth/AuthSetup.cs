using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authorization;

namespace Taprakit.Api.Auth;

internal static class AuthSetup
{
    public const string OwnerPolicy = "owner";

    /// <summary>Header the React app sends on every state-changing admin request (CSRF defence alongside SameSite=Lax).</summary>
    public const string CsrfHeader = "X-Requested-With";
    public const string CsrfHeaderValue = "taprakit";

    public static IServiceCollection AddOwnerAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<OwnerOptions>().Bind(configuration.GetSection(OwnerOptions.Section));

        var authentication = services.AddAuthentication(options =>
            {
                options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                // API calls without a session get 401 from the cookie handler, not a redirect to Google.
                options.DefaultChallengeScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            })
            .AddCookie(options =>
            {
                options.Cookie.Name = "taprakit.auth";
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.ExpireTimeSpan = TimeSpan.FromDays(7);
                options.SlidingExpiration = true;
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                };
            });

        // Without credentials the Google handler fails every request, so the public page would go down too.
        // Leave it out instead; /auth/login then explains what to configure.
        var clientId = configuration["Authentication:Google:ClientId"];
        var clientSecret = configuration["Authentication:Google:ClientSecret"];
        if (!string.IsNullOrWhiteSpace(clientId) && !string.IsNullOrWhiteSpace(clientSecret))
        {
            authentication.AddGoogle(options =>
            {
                options.ClientId = clientId;
                options.ClientSecret = clientSecret;
                options.ClaimActions.MapJsonKey("picture", "picture");
                options.Events.OnTicketReceived = RejectStrangers;
            });
        }

        services.AddSingleton<IAuthorizationHandler, OwnerRequirementHandler>();
        services.AddAuthorizationBuilder()
            .AddPolicy(OwnerPolicy, policy => policy
                .RequireAuthenticatedUser()
                .AddRequirements(new OwnerRequirement()));

        return services;
    }

    /// <summary>Requires the owner's session, and the CSRF header on anything that is not a read.</summary>
    public static TBuilder RequireOwner<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder =>
        builder.RequireAuthorization(OwnerPolicy).AddEndpointFilter(CsrfHeaderFilter);

    private static ValueTask<object?> CsrfHeaderFilter(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var request = context.HttpContext.Request;
        if (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method)
            || string.Equals(request.Headers[CsrfHeader], CsrfHeaderValue, StringComparison.Ordinal))
            return next(context);

        return ValueTask.FromResult<object?>(Problems.Forbidden("Missing the X-Requested-With header."));
    }

    // Anyone can sign in with Google; only the owner gets a session.
    private static Task RejectStrangers(TicketReceivedContext context)
    {
        var owner = context.HttpContext.RequestServices.GetRequiredService<IOptions<OwnerOptions>>().Value;
        if (!owner.IsAllowed(context.Principal?.FindFirstValue(ClaimTypes.Email)))
        {
            context.Response.Redirect(owner.FrontendUrl("/admin?error=not-allowed"));
            context.HandleResponse();
        }

        return Task.CompletedTask;
    }
}

internal sealed class OwnerRequirement : IAuthorizationRequirement;

internal sealed class OwnerRequirementHandler(IOptionsMonitor<OwnerOptions> options) : AuthorizationHandler<OwnerRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, OwnerRequirement requirement)
    {
        if (options.CurrentValue.IsAllowed(context.User.FindFirstValue(ClaimTypes.Email)))
            context.Succeed(requirement);
        return Task.CompletedTask;
    }
}

/// <summary>Kept so <see cref="GoogleDefaults"/> stays the single source of the scheme name.</summary>
internal static class AuthSchemes
{
    public const string Google = GoogleDefaults.AuthenticationScheme;
}
