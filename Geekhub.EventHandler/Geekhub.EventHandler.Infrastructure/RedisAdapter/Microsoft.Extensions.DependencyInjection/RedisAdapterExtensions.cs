using Geekhub.EventHandler.Domain.Adapters;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace Geekhub.EventHandler.Infrastructure.RedisAdapter.Microsoft.Extensions.DependencyInjection;

public static class RedisAdapterExtensions
{
    public static IServiceCollection AddRedisAdapter(this IServiceCollection services, Action<RedisAdapterOptions> configureOptions)
    {
        var options = new RedisAdapterOptions();
        configureOptions(options);

        if (string.IsNullOrWhiteSpace(options.Configuration))
        {
            throw new ArgumentException("Configure RedisAdapterOptions:Configuration com a conexao do Redis.", nameof(configureOptions));
        }

        services.AddSingleton(options);
        services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(options.Configuration));
        services.AddScoped<IRedisAdapter, RedisAdapter>();
        return services;
    }
}
