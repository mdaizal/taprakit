namespace Taprakit.Api.Features.Links;

public sealed record SetLinkEnabledRequest(bool Enabled);

internal sealed class SetLinkEnabledEndpoint : IEndpoint
{
    public void Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPatch("/api/admin/links/{id:guid}/enabled", HandleAsync)
            .RequireOwner()
            .WithTags("Links")
            .WithName("SetLinkEnabled")
            .WithSummary("Shows or hides a link on the public page");

    private static Task<Results<Ok<LinkResponse>, ProblemHttpResult>> HandleAsync(
        Guid id, SetLinkEnabledRequest request, SetLinkEnabledHandler handler, CancellationToken ct) =>
        handler.HandleAsync(id, request, ct);
}

internal sealed class SetLinkEnabledHandler(LinkStore links, TimeProvider clock) : IHandler
{
    public async Task<Results<Ok<LinkResponse>, ProblemHttpResult>> HandleAsync(
        Guid id, SetLinkEnabledRequest request, CancellationToken ct)
    {
        var link = await links.GetAsync(id, ct);
        if (link is null)
            return Problems.NotFound();

        var updated = link with { Enabled = request.Enabled, UpdatedAt = clock.GetUtcNow() };
        await links.PutAsync(updated, ct);
        return TypedResults.Ok(LinkResponse.From(updated));
    }
}
