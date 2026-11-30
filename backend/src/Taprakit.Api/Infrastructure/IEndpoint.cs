namespace Taprakit.Api.Infrastructure;

/// <summary>One feature's HTTP endpoint. Discovered by <see cref="EndpointExtensions.MapEndpoints"/>; no registration needed.</summary>
internal interface IEndpoint
{
    void Map(IEndpointRouteBuilder endpoints);
}

/// <summary>Marks a feature handler so it is registered as scoped. Handlers have different HandleAsync signatures.</summary>
#pragma warning disable CA1040 // Intentional marker interface.
internal interface IHandler;
#pragma warning restore CA1040
