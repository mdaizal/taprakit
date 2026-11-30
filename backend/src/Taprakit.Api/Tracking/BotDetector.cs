namespace Taprakit.Api.Tracking;

/// <summary>
/// Spots link-preview crawlers and bots so they do not inflate counts. Social apps fetch every link
/// they display to build a preview card, which would otherwise look like a click.
/// </summary>
internal static class BotDetector
{
    private static readonly string[] Markers =
    [
        "bot", "crawler", "spider", "slurp", "preview", "facebookexternalhit", "facebookcatalog",
        "embedly", "whatsapp/", "skypeuripreview", "headlesschrome", "python-requests", "go-http-client",
    ];

    public static bool IsBot(string? userAgent) =>
        string.IsNullOrWhiteSpace(userAgent)
        || Markers.Any(m => userAgent.Contains(m, StringComparison.OrdinalIgnoreCase));
}
