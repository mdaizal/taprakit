using System.Net;
using System.Net.Http.Json;
using Taprakit.Api.Features.Links;
using Taprakit.Api.Features.PublicPage;
using Taprakit.Api.Features.Stats;
using Taprakit.Api.Persistence;

namespace Taprakit.Api.Tests;

[Collection(ApiGroup.Name)]
public sealed class ApiTests(ApiFactory api)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AdminLinks_Anonymous_Returns401()
    {
        var response = await api.Visitor().GetAsync("/api/admin/links", Ct);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AdminLinks_SignedInStranger_Returns403()
    {
        var response = await api.SignedIn("someone@else.test").GetAsync("/api/admin/links", Ct);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CreateLink_WithoutCsrfHeader_Returns403()
    {
        var response = await api.SignedIn(csrfHeader: false).PostAsJsonAsync("/api/admin/links", Affiliate("No header"), ApiFactory.Json, Ct);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CreateLink_InvalidUrl_ReturnsValidationProblem()
    {
        var request = new LinkRequest(LinkKind.Affiliate, "Bad", new Uri("ftp://example.com/file"), null);
        var response = await api.SignedIn().PostAsJsonAsync("/api/admin/links", request, ApiFactory.Json, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("url", await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task CreateLink_SocialWithoutPlatform_ReturnsValidationProblem()
    {
        var request = new LinkRequest(LinkKind.Social, "Insta", new Uri("https://instagram.com/me"), null);
        var response = await api.SignedIn().PostAsJsonAsync("/api/admin/links", request, ApiFactory.Json, Ct);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PublicPage_ShowsEnabledLinks_AndHidesDisabledOnes()
    {
        var owner = api.SignedIn();
        var link = await CreateAsync(owner, Affiliate("Toggle me"));

        Assert.Contains(await PublicAffiliateIdsAsync(), id => id == link.Id);

        var disable = await owner.PatchAsJsonAsync($"/api/admin/links/{link.Id}/enabled", new SetLinkEnabledRequest(false), ApiFactory.Json, Ct);
        Assert.Equal(HttpStatusCode.OK, disable.StatusCode);
        Assert.DoesNotContain(await PublicAffiliateIdsAsync(), id => id == link.Id);

        var follow = await api.Visitor().GetAsync($"/r/{link.Id}?src=instagram", Ct);
        Assert.Equal(HttpStatusCode.NotFound, follow.StatusCode);
    }

    [Fact]
    public async Task FollowLink_RedirectsAndCountsClickBySource()
    {
        var link = await CreateAsync(api.SignedIn(), Affiliate("Counted"));
        var visitor = api.Visitor();

        var first = await visitor.GetAsync($"/r/{link.Id}?src=instagram", Ct);
        await visitor.GetAsync($"/r/{link.Id}?src=ig", Ct);
        await visitor.GetAsync($"/r/{link.Id}?src=myspace", Ct);

        Assert.Equal(HttpStatusCode.Redirect, first.StatusCode);
        Assert.Equal(link.Url, first.Headers.Location);

        var stats = await StatsForAsync(link.Id);
        Assert.Equal(3, stats!.Clicks);
        Assert.Contains(new SourceCount("instagram", 2), stats!.BySource);
        Assert.Contains(new SourceCount("other", 1), stats.BySource);
    }

    [Fact]
    public async Task FollowLink_PreviewCrawler_RedirectsButIsNotCounted()
    {
        var link = await CreateAsync(api.SignedIn(), Affiliate("Crawled"));
        var crawler = api.CreateClient(new() { AllowAutoRedirect = false });
        crawler.DefaultRequestHeaders.UserAgent.ParseAdd("facebookexternalhit/1.1");

        var response = await crawler.GetAsync($"/r/{link.Id}?src=facebook", Ct);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Null(await StatsForAsync(link.Id, allowMissing: true));
    }

    [Theory]
    [InlineData("tiktok", null, "tiktok")]
    [InlineData(null, "https://l.instagram.com/", "instagram")]
    [InlineData("unknown-thing", null, "other")]
    [InlineData(null, null, "direct")]
    public async Task TrackVisit_ReturnsNormalisedSource(string? src, string? referrer, string expected)
    {
        var response = await api.Visitor().PostAsJsonAsync("/api/track/visit", new TrackVisitRequest(src, referrer), ApiFactory.Json, Ct);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<TrackVisitResponse>(ApiFactory.Json, Ct);
        Assert.Equal(expected, body!.Source);
    }

    [Fact]
    public async Task ReorderLinks_SetsDisplayOrder()
    {
        var owner = api.SignedIn();
        var a = await CreateAsync(owner, Affiliate("A"));
        var b = await CreateAsync(owner, Affiliate("B"));

        var reorder = await owner.PutAsJsonAsync("/api/admin/links/order", new ReorderLinksRequest([b.Id, a.Id]), ApiFactory.Json, Ct);
        Assert.Equal(HttpStatusCode.NoContent, reorder.StatusCode);

        var ids = (await owner.GetFromJsonAsync<List<LinkResponse>>("/api/admin/links", ApiFactory.Json, Ct))!.Select(l => l.Id).ToList();
        Assert.True(ids.IndexOf(b.Id) < ids.IndexOf(a.Id));
    }

    [Fact]
    public async Task Stats_RangeOverNinetyDays_Returns422()
    {
        var response = await api.SignedIn().GetAsync("/api/admin/stats?from=2026-01-01&to=2026-06-01", Ct);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    private static LinkRequest Affiliate(string title) =>
        new(LinkKind.Affiliate, title, new Uri($"https://shop.example.test/{Guid.NewGuid():N}"), null);

    private static async Task<LinkResponse> CreateAsync(HttpClient owner, LinkRequest request)
    {
        var response = await owner.PostAsJsonAsync("/api/admin/links", request, ApiFactory.Json, Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<LinkResponse>(ApiFactory.Json, Ct))!;
    }

    private async Task<List<Guid>> PublicAffiliateIdsAsync()
    {
        var page = await api.Visitor().GetFromJsonAsync<PublicPageResponse>("/api/public/page", ApiFactory.Json, Ct);
        return [.. page!.Affiliate.Select(l => l.Id)];
    }

    private async Task<LinkStats?> StatsForAsync(Guid linkId, bool allowMissing = false)
    {
        var stats = await api.SignedIn().GetFromJsonAsync<StatsResponse>("/api/admin/stats", ApiFactory.Json, Ct);
        var link = stats!.Links.FirstOrDefault(l => l.LinkId == linkId);
        if (!allowMissing)
            Assert.NotNull(link);
        return link;
    }
}
