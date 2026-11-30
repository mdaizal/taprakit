namespace Taprakit.Api.Features.Links;

internal sealed class ListLinksEndpoint : IEndpoint
{
    public void Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/api/admin/links", HandleAsync)
            .RequireOwner()
            .WithTags("Links")
            .WithName("ListLinks")
            .WithSummary("All links, enabled or not, in display order");

    private static async Task<Ok<IReadOnlyList<LinkResponse>>> HandleAsync(LinkStore links, CancellationToken ct) =>
        TypedResults.Ok<IReadOnlyList<LinkResponse>>([.. (await links.ListAsync(ct)).Select(LinkResponse.From)]);
}
