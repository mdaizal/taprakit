using Taprakit.Api.Tracking;

namespace Taprakit.Api.Tests;

public sealed class TrafficSourceTests
{
    [Theory]
    [InlineData("instagram", null, "instagram")]
    [InlineData("IG", null, "instagram")]
    [InlineData(" twitter ", null, "x")]
    [InlineData("myspace", null, "other")]
    [InlineData(null, null, "direct")]
    [InlineData("", "https://l.instagram.com/?u=abc", "instagram")]
    [InlineData(null, "https://m.youtube.com/watch?v=1", "youtube")]
    [InlineData(null, "https://t.co/xyz", "x")]
    [InlineData(null, "https://lm.facebook.com/l.php", "facebook")]
    [InlineData(null, "https://www.google.com/", "other")]
    [InlineData(null, "not a url", "direct")]
    [InlineData("tiktok", "https://www.youtube.com/", "tiktok")] // the tag wins over the referrer
    public void Resolve_TagOrReferrer_ReturnsKnownSource(string? tag, string? referrer, string expected) =>
        Assert.Equal(expected, TrafficSource.Resolve(tag, referrer));

    [Theory]
    [InlineData("facebookexternalhit/1.1 (+http://www.facebook.com/externalhit_uatext.php)", true)]
    [InlineData("Twitterbot/1.0", true)]
    [InlineData("WhatsApp/2.23.20.0", true)]
    [InlineData("", true)]
    [InlineData(ApiFactory.BrowserAgent, false)]
    public void IsBot_KnownCrawlers_AreDetected(string userAgent, bool expected) =>
        Assert.Equal(expected, BotDetector.IsBot(userAgent));
}
