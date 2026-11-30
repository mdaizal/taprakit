namespace Taprakit.Api.Features.Stats;

public sealed record SourceCount(string Source, long Count);

public sealed record LinkStats(Guid LinkId, string Title, LinkKind? Kind, long Clicks, IReadOnlyList<SourceCount> BySource);

public sealed record DailyStats(DateOnly Date, long Visits, long Clicks);

/// <summary>Visits and clicks per traffic source for a range of UTC days, both ends included.</summary>
public sealed record StatsResponse(
    DateOnly From,
    DateOnly To,
    long TotalVisits,
    long TotalClicks,
    IReadOnlyList<SourceCount> VisitsBySource,
    IReadOnlyList<SourceCount> ClicksBySource,
    IReadOnlyList<LinkStats> Links,
    IReadOnlyList<DailyStats> Daily);

internal sealed class GetStatsEndpoint : IEndpoint
{
    public void Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/api/admin/stats", HandleAsync)
            .RequireOwner()
            .WithTags("Stats")
            .WithName("GetStats")
            .WithSummary("Visits and clicks by traffic source. Defaults to the last 30 days; at most 90 days");

    private static Task<Results<Ok<StatsResponse>, ProblemHttpResult>> HandleAsync(
        DateOnly? from, DateOnly? to, GetStatsHandler handler, CancellationToken ct) =>
        handler.HandleAsync(from, to, ct);
}

internal sealed class GetStatsHandler(StatsStore stats, LinkStore links, TimeProvider clock) : IHandler
{
    public const int MaxDays = 90;

    public async Task<Results<Ok<StatsResponse>, ProblemHttpResult>> HandleAsync(DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        var end = to ?? DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var start = from ?? end.AddDays(-29);
        if (start > end)
            return Problems.RuleBroken("stats.invalid-range", "from must be on or before to.");
        if (end.DayNumber - start.DayNumber + 1 > MaxDays)
            return Problems.RuleBroken("stats.range-too-large", $"The range can be at most {MaxDays} days.");

        var days = Enumerable.Range(0, end.DayNumber - start.DayNumber + 1).Select(start.AddDays).ToList();
        var perDay = await Task.WhenAll(days.Select(d => stats.GetDayAsync(d, ct)));
        var linksById = (await links.ListAsync(ct)).ToDictionary(l => l.Id);

        var visits = new Dictionary<string, long>(StringComparer.Ordinal);
        var clicks = new Dictionary<string, long>(StringComparer.Ordinal);
        var clicksByLink = new Dictionary<Guid, Dictionary<string, long>>();
        var daily = new List<DailyStats>(days.Count);

        for (var i = 0; i < days.Count; i++)
        {
            long dayVisits = 0, dayClicks = 0;
            foreach (var (sortKey, count) in perDay[i])
            {
                if (sortKey.StartsWith(Keys.VisitPrefix, StringComparison.Ordinal))
                {
                    Add(visits, sortKey[Keys.VisitPrefix.Length..], count);
                    dayVisits += count;
                }
                else if (TryParseClick(sortKey, out var linkId, out var source))
                {
                    Add(clicks, source, count);
                    if (!clicksByLink.TryGetValue(linkId, out var bySource))
                        clicksByLink[linkId] = bySource = new Dictionary<string, long>(StringComparer.Ordinal);
                    Add(bySource, source, count);
                    dayClicks += count;
                }
            }

            daily.Add(new DailyStats(days[i], dayVisits, dayClicks));
        }

        var linkStats = clicksByLink
            .Select(entry =>
            {
                linksById.TryGetValue(entry.Key, out var link);
                return new LinkStats(entry.Key, link?.Title ?? "(deleted link)", link?.Kind,
                    entry.Value.Values.Sum(), Sorted(entry.Value));
            })
            .OrderByDescending(l => l.Clicks)
            .ToList();

        return TypedResults.Ok(new StatsResponse(
            start, end, visits.Values.Sum(), clicks.Values.Sum(), Sorted(visits), Sorted(clicks), linkStats, daily));
    }

    // CLICK#{linkId:N}#{source}
    private static bool TryParseClick(string sortKey, out Guid linkId, out string source)
    {
        linkId = Guid.Empty;
        source = string.Empty;
        if (!sortKey.StartsWith(Keys.ClickPrefix, StringComparison.Ordinal))
            return false;

        var rest = sortKey.AsSpan(Keys.ClickPrefix.Length);
        var hash = rest.IndexOf('#');
        if (hash < 0 || !Guid.TryParseExact(rest[..hash], "N", out linkId))
            return false;

        source = rest[(hash + 1)..].ToString();
        return true;
    }

    private static void Add(Dictionary<string, long> totals, string key, long count) =>
        totals[key] = totals.GetValueOrDefault(key) + count;

    private static List<SourceCount> Sorted(Dictionary<string, long> totals) =>
        [.. totals.OrderByDescending(t => t.Value).ThenBy(t => t.Key, StringComparer.Ordinal).Select(t => new SourceCount(t.Key, t.Value))];
}
