using Geekhub.EventHandler.Domain.Adapters;
using Microsoft.Extensions.DependencyInjection;

namespace Geekhub.EventHandler.Infrastructure.Neo4JAdapter.Microsoft.Extensions.DependencyInjection;

public static class Neo4JAdapterExtensions
{
    public static IServiceCollection AddNeo4JAdapter(this IServiceCollection services, Action<Neo4JAdapterOptions> configureOptions)
    {
        var options = new Neo4JAdapterOptions();
        configureOptions(options);

        if (string.IsNullOrWhiteSpace(options.ConnectionString))
        {
            throw new ArgumentException("Configure Neo4JAdapterOptions:ConnectionString com a conexão do Neo4j.", nameof(configureOptions));
        }

        services.AddSingleton(options);
        services.AddSingleton<INeo4JAdapter, Neo4JAdapter>();
        return services;
    }
}
