namespace Taprakit.Api.Auth;

internal sealed class OwnerOptions
{
    public const string Section = "Auth";

    /// <summary>Google account emails allowed into the admin page. Set in user secrets, never in appsettings.json.</summary>
    public IList<string> AllowedEmails { get; } = [];

    /// <summary>
    /// Where the React app is served, for redirects after sign-in. Local dev: http://localhost:5173.
    /// Leave empty when the app and API share one origin (CloudFront on AWS).
    /// </summary>
    public Uri? FrontendBaseUrl { get; set; }

    public bool IsAllowed(string? email) =>
        !string.IsNullOrWhiteSpace(email)
        && AllowedEmails.Any(e => string.Equals(e.Trim(), email.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>Builds the post-sign-in redirect. Only local paths are accepted, so this is not an open redirect.</summary>
    public string FrontendUrl(string? path)
    {
        var local = path is ['/', not '/' and not '\\', ..] or "/" ? path : "/admin";
        return FrontendBaseUrl is null ? local : new Uri(FrontendBaseUrl, local).ToString();
    }
}
