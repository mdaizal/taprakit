using Microsoft.Net.Http.Headers;

namespace Taprakit.Api.Features.PublicPage;

internal sealed class FollowLinkEndpoint : IEndpoint
{
    public void Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/r/{id:guid}", HandleAsync)
            .WithTags("Public")
            .WithName("FollowLink")
            .WithSummary("Counts a click for its traffic source, then redirects to the link's URL");

    private static Task<Results<RedirectHttpResult, ProblemHttpResult>> HandleAsync(
        Guid id, string? src, HttpContext http, FollowLinkHandler handler, CancellationToken ct) =>
        handler.HandleAsync(id, src, http.Request.Headers[HeaderNames.UserAgent], ct);
}

internal sealed class FollowLinkHandler(LinkStore links, StatsStore stats, TimeProvider clock) : IHandler
{
    public async Task<Results<RedirectHttpResult, ProblemHttpResult>> HandleAsync(
        Guid id, string? src, string? userAgent, CancellationToken ct)
    {
        // Only stored, enabled URLs are redirect targets, so this cannot be used as an open redirect.
        var link = await links.GetAsync(id, ct);
        if (link is not { Enabled: true })
            return Problems.NotFound("This link is not available.");

        if (!BotDetector.IsBot(userAgent))
        {
            var day = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
            await stats.IncrementClickAsync(day, link.Id, TrafficSource.FromTag(src), ct);
        }

        return TypedResults.Redirect(link.Url.ToString());
    }
}
