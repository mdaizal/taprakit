namespace Taprakit.Api.Persistence;

public enum LinkKind
{
    Social,
    Affiliate,
}

/// <summary>A link shown on the public page. Social links render as icons; affiliate links as buttons.</summary>
internal sealed record Link(
    Guid Id,
    LinkKind Kind,
    string Title,
    Uri Url,
    string? Platform,
    bool Enabled,
    int SortOrder,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

internal sealed record Profile(string DisplayName, string Bio, Uri? AvatarUrl)
{
    public static Profile Default { get; } = new("Your name", "Add a short bio in the admin page.", null);
}
