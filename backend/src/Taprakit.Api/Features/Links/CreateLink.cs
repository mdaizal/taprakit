namespace Taprakit.Api.Features.Links;

internal sealed class CreateLinkEndpoint : IEndpoint
{
    public void Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/api/admin/links", HandleAsync)
            .RequireOwner()
            .WithTags("Links")
            .WithName("CreateLink")
            .WithSummary("Adds a link at the end of the list");

    private static Task<Created<LinkResponse>> HandleAsync(LinkRequest request, CreateLinkHandler handler, CancellationToken ct) =>
        handler.HandleAsync(request, ct);
}

internal sealed class CreateLinkHandler(LinkStore links, TimeProvider clock) : IHandler
{
    public async Task<Created<LinkResponse>> HandleAsync(LinkRequest request, CancellationToken ct)
    {
        var existing = await links.ListAsync(ct);
        var now = clock.GetUtcNow();
        var link = new Link(
            Guid.CreateVersion7(now),
            request.Kind,
            request.Title.Trim(),
            request.Url,
            Normalise(request.Platform),
            request.Enabled,
            existing.Count == 0 ? 0 : existing.Max(l => l.SortOrder) + 1,
            now,
            now);

        await links.PutAsync(link, ct);
        return TypedResults.Created($"/api/admin/links/{link.Id}", LinkResponse.From(link));
    }

    /// <summary>Stores known platforms in their canonical lower-case spelling; free text (affiliate labels) as typed.</summary>
    internal static string? Normalise(string? platform)
    {
        if (string.IsNullOrWhiteSpace(platform))
            return null;

        var trimmed = platform.Trim();
        return LinkRequestValidator.SocialPlatforms.FirstOrDefault(p => string.Equals(p, trimmed, StringComparison.OrdinalIgnoreCase))
            ?? trimmed;
    }
}
