namespace Taprakit.Api.Features.Links;

internal sealed class DeleteLinkEndpoint : IEndpoint
{
    public void Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapDelete("/api/admin/links/{id:guid}", HandleAsync)
            .RequireOwner()
            .WithTags("Links")
            .WithName("DeleteLink")
            .WithSummary("Deletes a link. Its past click counts stay in the stats");

    private static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(Guid id, LinkStore links, CancellationToken ct) =>
        await links.DeleteAsync(id, ct) ? TypedResults.NoContent() : Problems.NotFound();
}
