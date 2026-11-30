namespace Taprakit.Api.Infrastructure;

internal static class EndpointExtensions
{
    /// <summary>Registers every IHandler and validator in the assembly.</summary>
    public static IServiceCollection AddFeatures(this IServiceCollection services)
    {
        var assembly = typeof(EndpointExtensions).Assembly;
        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);
        foreach (var handler in Concrete<IHandler>())
            services.AddScoped(handler);
        return services;
    }

    /// <summary>Maps every IEndpoint in the assembly under one root group with request validation.</summary>
    public static IEndpointRouteBuilder MapEndpoints(this IEndpointRouteBuilder app)
    {
        var root = app.MapGroup(string.Empty)
            .AddEndpointFilterFactory(RequestValidation.Create);

        foreach (var type in Concrete<IEndpoint>())
            ((IEndpoint)Activator.CreateInstance(type)!).Map(root);

        return app;
    }

    // Sorted so routes and the OpenAPI document come out in the same order on every build.
    private static IEnumerable<Type> Concrete<T>() =>
        typeof(EndpointExtensions).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(T).IsAssignableFrom(t))
            .OrderBy(t => t.FullName, StringComparer.Ordinal);
}
