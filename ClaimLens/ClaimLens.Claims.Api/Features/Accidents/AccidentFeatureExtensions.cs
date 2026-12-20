namespace ClaimLens.Claims.Api.Features.Accidents;

public static class AccidentFeatureExtensions
{
    public static IServiceCollection AddAccidentFeature(this IServiceCollection services) =>
        services.AddScoped<IAccidentService, AccidentService>();
}
