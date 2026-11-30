using System.Threading.RateLimiting;

namespace Taprakit.Api.Tracking;

internal static class TrackingRateLimits
{
    public const string Policy = "tracking";

    /// <summary>Caps how fast one client can add to the counters, so a script cannot inflate them cheaply.</summary>
    public static IServiceCollection AddTrackingRateLimits(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(Policy, http => RateLimitPartition.GetFixedWindowLimiter(
                http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1) }));
        });
}
