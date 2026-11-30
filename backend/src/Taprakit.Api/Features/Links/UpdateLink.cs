namespace Taprakit.Api.Features.Links;

internal sealed class UpdateLinkEndpoint : IEndpoint
{
    public void Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPut("/api/admin/links/{id:guid}", HandleAsync)
            .RequireOwner()
            .WithTags("Links")
            .WithName("UpdateLink")
            .WithSummary("Replaces a link's kind, title, URL, platform and enabled flag");

    private static Task<Results<Ok<LinkResponse>, ProblemHttpResult>> HandleAsync(
        Guid id, LinkRequest request, UpdateLinkHandler handler, CancellationToken ct) =>
        handler.HandleAsync(id, request, ct);
}

internal sealed class UpdateLinkHandler(LinkStore links, TimeProvider clock) : IHandler
{
    public async Task<Results<Ok<LinkResponse>, ProblemHttpResult>> HandleAsync(Guid id, LinkRequest request, CancellationToken ct)
    {
        var link = await links.GetAsync(id, ct);
        if (link is null)
            return Problems.NotFound();

        var updated = link with
        {
            Kind = request.Kind,
            Title = request.Title.Trim(),
            Url = request.Url,
            Platform = CreateLinkHandler.Normalise(request.Platform),
            Enabled = request.Enabled,
            UpdatedAt = clock.GetUtcNow(),
        };

        await links.PutAsync(updated, ct);
        return TypedResults.Ok(LinkResponse.From(updated));
    }
}
