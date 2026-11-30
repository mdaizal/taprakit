namespace Taprakit.Api.Features.Links;

/// <param name="Ids">Every link id in the new display order.</param>
public sealed record ReorderLinksRequest(IReadOnlyList<Guid> Ids);

internal sealed class ReorderLinksRequestValidator : AbstractValidator<ReorderLinksRequest>
{
    public ReorderLinksRequestValidator()
    {
        RuleFor(r => r.Ids).NotEmpty().Must(ids => ids.Count <= 200).WithMessage("At most 200 links can be ordered.");
        RuleFor(r => r.Ids).Must(ids => ids.Distinct().Count() == ids.Count).WithMessage("Ids must not repeat.")
            .When(r => r.Ids is not null);
    }
}

internal sealed class ReorderLinksEndpoint : IEndpoint
{
    public void Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPut("/api/admin/links/order", HandleAsync)
            .RequireOwner()
            .WithTags("Links")
            .WithName("ReorderLinks")
            .WithSummary("Sets the display order of the links");

    private static async Task<NoContent> HandleAsync(
        ReorderLinksRequest request, LinkStore links, TimeProvider clock, CancellationToken ct)
    {
        await links.SetSortOrderAsync(request.Ids, clock.GetUtcNow(), ct);
        return TypedResults.NoContent();
    }
}
