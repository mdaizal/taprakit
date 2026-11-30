namespace Taprakit.Api.Features.Links;

public sealed record LinkResponse(
    Guid Id,
    LinkKind Kind,
    string Title,
    Uri Url,
    string? Platform,
    bool Enabled,
    int SortOrder,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    internal static LinkResponse From(Link link) => new(
        link.Id, link.Kind, link.Title, link.Url, link.Platform, link.Enabled, link.SortOrder, link.CreatedAt, link.UpdatedAt);
}

/// <summary>
/// Body for creating or replacing a link. Platform picks the icon: required for social links
/// (instagram, tiktok, website...), optional free text for affiliate links.
/// </summary>
public sealed record LinkRequest(LinkKind Kind, string Title, Uri Url, string? Platform, bool Enabled = true);

internal sealed class LinkRequestValidator : AbstractValidator<LinkRequest>
{
    /// <summary>Icons the public page can draw for social links.</summary>
    public static IReadOnlyList<string> SocialPlatforms { get; } = [.. TrafficSource.Platforms, "website"];

    private static readonly string[] Schemes = [Uri.UriSchemeHttps, Uri.UriSchemeHttp, Uri.UriSchemeMailto];

    public LinkRequestValidator()
    {
        RuleFor(r => r.Kind).IsInEnum();
        RuleFor(r => r.Title).NotEmpty().MaximumLength(100);
        RuleFor(r => r.Url)
            .NotNull()
            .Must(u => u.IsAbsoluteUri && Schemes.Contains(u.Scheme, StringComparer.OrdinalIgnoreCase))
            .WithMessage("Url must be an absolute http, https or mailto address.")
            .Must(u => u.OriginalString.Length <= 2048)
            .WithMessage("Url must be 2048 characters or fewer.");
        RuleFor(r => r.Platform)
            .NotEmpty()
            .Must(p => SocialPlatforms.Contains(p, StringComparer.OrdinalIgnoreCase))
            .WithMessage($"Platform must be one of: {string.Join(", ", SocialPlatforms)}.")
            .When(r => r.Kind == LinkKind.Social);
        RuleFor(r => r.Platform).MaximumLength(30);
    }
}
