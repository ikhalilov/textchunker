using System.Reflection;

using TextChunker.Api.Endpoints;

namespace TextChunker.Api.Extensions;

public static class EndpointMapperExtensions
{
    /// <summary>
    /// Registers every <see cref="IEndpoint"/> implementation discovered in the assembly by
    /// invoking its static <c>Map</c> method through reflection.
    /// </summary>
    public static IEndpointRouteBuilder MapEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var endpointMethods = typeof(IEndpoint).Assembly.GetTypes()
            .Where(type => typeof(IEndpoint).IsAssignableFrom(type) && !type.IsAbstract && !type.IsInterface)
            .Select(type => type.GetMethod("Map", BindingFlags.Public | BindingFlags.Static))
            .Where(method => method is not null);

        foreach (var method in endpointMethods)
        {
            method!.Invoke(null, new object[] { endpoints });
        }

        return endpoints;
    }
}
