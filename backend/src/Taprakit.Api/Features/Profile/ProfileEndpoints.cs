namespace Taprakit.Api.Features.Profile;

public sealed record ProfileResponse(string DisplayName, string Bio, Uri? AvatarUrl);

public sealed record UpdateProfileRequest(string DisplayName, string? Bio, Uri? AvatarUrl);

internal sealed class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
{
    public UpdateProfileRequestValidator()
    {
        RuleFor(r => r.DisplayName).NotEmpty().MaximumLength(60);
        RuleFor(r => r.Bio).MaximumLength(300);
        RuleFor(r => r.AvatarUrl)
            .Must(u => u!.IsAbsoluteUri && (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp))
            .WithMessage("AvatarUrl must be an absolute http or https address.")
            .When(r => r.AvatarUrl is not null);
    }
}

internal sealed class GetProfileEndpoint : IEndpoint
{
    public void Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/api/admin/profile", HandleAsync)
            .RequireOwner()
            .WithTags("Profile")
            .WithName("GetProfile")
            .WithSummary("The name, bio and avatar shown on the public page");

    private static async Task<Ok<ProfileResponse>> HandleAsync(ProfileStore profiles, CancellationToken ct)
    {
        var profile = await profiles.GetAsync(ct);
        return TypedResults.Ok(new ProfileResponse(profile.DisplayName, profile.Bio, profile.AvatarUrl));
    }
}

internal sealed class UpdateProfileEndpoint : IEndpoint
{
    public void Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPut("/api/admin/profile", HandleAsync)
            .RequireOwner()
            .WithTags("Profile")
            .WithName("UpdateProfile")
            .WithSummary("Replaces the name, bio and avatar");

    private static async Task<Ok<ProfileResponse>> HandleAsync(
        UpdateProfileRequest request, ProfileStore profiles, CancellationToken ct)
    {
        var profile = new Persistence.Profile(request.DisplayName.Trim(), request.Bio?.Trim() ?? string.Empty, request.AvatarUrl);
        await profiles.PutAsync(profile, ct);
        return TypedResults.Ok(new ProfileResponse(profile.DisplayName, profile.Bio, profile.AvatarUrl));
    }
}
