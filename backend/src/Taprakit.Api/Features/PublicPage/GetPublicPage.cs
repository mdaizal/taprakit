namespace Taprakit.Api.Features.PublicPage;

/// <summary>A link as visitors see it. The target URL is left out: the page links through /r/{id} so clicks are counted.</summary>
public sealed record PublicLink(Guid Id, string Title, string? Platform);

public sealed record PublicProfile(string DisplayName, string Bio, Uri? AvatarUrl);

public sealed record PublicPageResponse(PublicProfile Profile, IReadOnlyList<PublicLink> Social, IReadOnlyList<PublicLink> Affiliate);

internal sealed class GetPublicPageEndpoint : IEndpoint
{
    public void Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/api/public/page", HandleAsync)
            .WithTags("Public")
            .WithName("GetPublicPage")
            .WithSummary("Profile and enabled links for the public page");

    private static Task<Ok<PublicPageResponse>> HandleAsync(GetPublicPageHandler handler, CancellationToken ct) =>
        handler.HandleAsync(ct);
}

internal sealed class GetPublicPageHandler(ProfileStore profiles, LinkStore links) : IHandler
{
    public async Task<Ok<PublicPageResponse>> HandleAsync(CancellationToken ct)
    {
        var profileTask = profiles.GetAsync(ct);
        var linksTask = links.ListAsync(ct);
        await Task.WhenAll(profileTask, linksTask);

        var profile = await profileTask;
        var enabled = (await linksTask).Where(l => l.Enabled).ToList();

        return TypedResults.Ok(new PublicPageResponse(
            new PublicProfile(profile.DisplayName, profile.Bio, profile.AvatarUrl),
            [.. enabled.Where(l => l.Kind == LinkKind.Social).Select(ToPublic)],
            [.. enabled.Where(l => l.Kind == LinkKind.Affiliate).Select(ToPublic)]));
    }

    private static PublicLink ToPublic(Link link) => new(link.Id, link.Title, link.Platform);
}
