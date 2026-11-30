using System.Collections.Frozen;

namespace Taprakit.Api.Tracking;

/// <summary>
/// Turns a <c>?src=</c> tag or a referrer into one of a fixed set of source names, so counters never
/// grow unbounded keys. Tagged URLs are the reliable signal: many in-app browsers strip the referrer.
/// </summary>
internal static class TrafficSource
{
    public const string Direct = "direct";
    public const string Other = "other";

    /// <summary>Platforms the admin page offers tagged links for, in display order.</summary>
    public static IReadOnlyList<string> Platforms { get; } =
    [
        "instagram", "tiktok", "youtube", "facebook", "x", "threads", "linkedin",
        "pinterest", "snapchat", "whatsapp", "telegram", "email",
    ];

    private static readonly FrozenDictionary<string, string> Aliases = BuildAliases();

    // Host suffix -> source. Checked against the referrer host and its parent domains.
    private static readonly FrozenDictionary<string, string> Hosts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["instagram.com"] = "instagram",
        ["tiktok.com"] = "tiktok",
        ["youtube.com"] = "youtube",
        ["youtu.be"] = "youtube",
        ["facebook.com"] = "facebook",
        ["fb.com"] = "facebook",
        ["fb.me"] = "facebook",
        ["messenger.com"] = "facebook",
        ["x.com"] = "x",
        ["twitter.com"] = "x",
        ["t.co"] = "x",
        ["threads.net"] = "threads",
        ["threads.com"] = "threads",
        ["linkedin.com"] = "linkedin",
        ["lnkd.in"] = "linkedin",
        ["pinterest.com"] = "pinterest",
        ["pin.it"] = "pinterest",
        ["snapchat.com"] = "snapchat",
        ["whatsapp.com"] = "whatsapp",
        ["wa.me"] = "whatsapp",
        ["t.me"] = "telegram",
        ["telegram.org"] = "telegram",
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    /// <summary>Normalises a <c>src</c> tag. Missing means direct; anything not on the list is other.</summary>
    public static string FromTag(string? tag) =>
        string.IsNullOrWhiteSpace(tag) ? Direct : Aliases.GetValueOrDefault(tag.Trim(), Other);

    /// <summary>Uses the tag when present, otherwise guesses from the referrer URL.</summary>
    public static string Resolve(string? tag, string? referrer)
    {
        if (!string.IsNullOrWhiteSpace(tag))
            return FromTag(tag);

        if (string.IsNullOrWhiteSpace(referrer) || !Uri.TryCreate(referrer, UriKind.Absolute, out var uri))
            return Direct;

        var host = uri.Host;
        while (true)
        {
            if (Hosts.TryGetValue(host, out var source))
                return source;

            var dot = host.IndexOf('.', StringComparison.Ordinal);
            if (dot < 0 || host.IndexOf('.', dot + 1) < 0)
                return Other;
            host = host[(dot + 1)..];
        }
    }

    private static FrozenDictionary<string, string> BuildAliases()
    {
        var aliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [Direct] = Direct,
            [Other] = Other,
            ["ig"] = "instagram",
            ["insta"] = "instagram",
            ["tt"] = "tiktok",
            ["yt"] = "youtube",
            ["fb"] = "facebook",
            ["twitter"] = "x",
            ["li"] = "linkedin",
            ["wa"] = "whatsapp",
        };
        foreach (var platform in Platforms)
            aliases[platform] = platform;
        return aliases.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
    }
}
