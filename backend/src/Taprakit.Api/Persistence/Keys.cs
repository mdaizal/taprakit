namespace Taprakit.Api.Persistence;

/// <summary>Single-table key layout. See docs/superpowers/specs/2026-11-30-taprakit-design.md.</summary>
internal static class Keys
{
    public const string Pk = "PK";
    public const string Sk = "SK";

    public const string ProfilePk = "PROFILE";
    public const string ProfileSk = "PROFILE";
    public const string LinkPk = "LINK";

    public const string VisitPrefix = "VISIT#";
    public const string ClickPrefix = "CLICK#";

    public static string LinkSk(Guid id) => string.Create(CultureInfo.InvariantCulture, $"LINK#{id:N}");

    public static string StatPk(DateOnly day) => string.Create(CultureInfo.InvariantCulture, $"STAT#{day:yyyy-MM-dd}");

    public static string VisitSk(string source) => VisitPrefix + source;

    public static string ClickSk(Guid linkId, string source) =>
        string.Create(CultureInfo.InvariantCulture, $"{ClickPrefix}{linkId:N}#{source}");

    public static Dictionary<string, AttributeValue> Key(string pk, string sk) => new(StringComparer.Ordinal)
    {
        [Pk] = new AttributeValue { S = pk },
        [Sk] = new AttributeValue { S = sk },
    };
}
