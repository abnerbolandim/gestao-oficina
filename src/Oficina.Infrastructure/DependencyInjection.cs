using System.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Oficina.Domain.Users;
using Oficina.Infrastructure.Live;
using Oficina.Infrastructure.Messaging;
using Oficina.Infrastructure.Persistence;

namespace Oficina.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Oficina")
            ?? throw new InvalidOperationException("Connection string 'Oficina' is missing.");

        services.AddSingleton<LiveChangeQueue>();
        services.AddScoped<LiveChangesInterceptor>();
        services.AddDbContext<OficinaDbContext>((provider, options) => options
            .UseNpgsql(connectionString, npgsql => npgsql.ConfigureDataSource(dataSource =>
                dataSource.ConfigureTracing(tracing => tracing.ConfigureCommandFilter(_ => Activity.Current is not null))))
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(provider.GetRequiredService<LiveChangesInterceptor>()));

        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

        services.AddOptions<RabbitMqOptions>()
            .Bind(configuration.GetSection(RabbitMqOptions.Section))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IEventPublisher, RabbitMqPublisher>();
        services.AddHostedService<OutboxProcessor>();
        services.AddSingleton<LiveChangesBus>();
        services.AddHostedService<LiveChangesPublisher>();

        return services;
    }
}
