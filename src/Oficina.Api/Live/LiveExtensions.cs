using Microsoft.AspNetCore.Http.Connections;

namespace Oficina.Api.Live;

public static class LiveExtensions
{
    public static IServiceCollection AddOficinaLive(this IServiceCollection services)
    {
        services.AddSignalR(options => options.MaximumReceiveMessageSize = 4 * 1024);
        services.AddHostedService<LiveListener>();
        return services;
    }

    public static IEndpointConventionBuilder MapOficinaLive(this IEndpointRouteBuilder app) =>
        app.MapHub<LiveHub>(LiveHub.Path, options => options.Transports = HttpTransportType.WebSockets);
}
