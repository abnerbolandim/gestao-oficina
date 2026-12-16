using Microsoft.AspNetCore.Http.Connections;

namespace Oficina.Api.Live;

public static class LiveExtensions
{
    public static IServiceCollection AddOficinaLive(this IServiceCollection services)
    {
        services.AddSignalR();
        services.AddHostedService<LiveListener>();
        return services;
    }

    public static IEndpointConventionBuilder MapOficinaLive(this IEndpointRouteBuilder app) =>
        app.MapHub<LiveHub>(LiveHub.Path, options => options.Transports = HttpTransportType.WebSockets);
}
