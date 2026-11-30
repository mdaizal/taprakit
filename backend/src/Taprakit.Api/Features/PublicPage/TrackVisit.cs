using Microsoft.Net.Http.Headers;

namespace Taprakit.Api.Features.PublicPage;

/// <param name="Src">The <c>?src=</c> tag from the page URL, if any.</param>
/// <param name="Referrer">The page's <c>document.referrer</c>, used when there is no tag.</param>
public sealed record TrackVisitRequest(string? Src, string? Referrer);

/// <param name="Source">The normalised source. The page adds it to every link so clicks carry the same source.</param>
public sealed record TrackVisitResponse(string Source);

internal sealed class TrackVisitRequestValidator : AbstractValidator<TrackVisitRequest>
{
    public TrackVisitRequestValidator()
    {
        RuleFor(r => r.Src).MaximumLength(50);
        RuleFor(r => r.Referrer).MaximumLength(2048);
    }
}

internal sealed class TrackVisitEndpoint : IEndpoint
{
    // Counted from JavaScript after the page renders: link-preview crawlers do not run scripts.
    public void Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/api/track/visit", HandleAsync)
            .RequireRateLimiting(TrackingRateLimits.Policy)
            .WithTags("Public")
            .WithName("TrackVisit")
            .WithSummary("Counts one page visit for its traffic source");

    private static Task<Ok<TrackVisitResponse>> HandleAsync(
        TrackVisitRequest request, HttpContext http, TrackVisitHandler handler, CancellationToken ct) =>
        handler.HandleAsync(request, http.Request.Headers[HeaderNames.UserAgent], ct);
}

internal sealed class TrackVisitHandler(StatsStore stats, TimeProvider clock) : IHandler
{
    public async Task<Ok<TrackVisitResponse>> HandleAsync(TrackVisitRequest request, string? userAgent, CancellationToken ct)
    {
        var source = TrafficSource.Resolve(request.Src, request.Referrer);
        if (!BotDetector.IsBot(userAgent))
            await stats.IncrementVisitAsync(DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime), source, ct);

        return TypedResults.Ok(new TrackVisitResponse(source));
    }
}
