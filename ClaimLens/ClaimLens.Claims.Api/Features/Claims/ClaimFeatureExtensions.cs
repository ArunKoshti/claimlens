namespace ClaimLens.Claims.Api.Features.Claims;

public static class ClaimFeatureExtensions
{
    public static IServiceCollection AddClaimFeature(this IServiceCollection services) =>
        services.AddScoped<IClaimService, ClaimService>();
}
