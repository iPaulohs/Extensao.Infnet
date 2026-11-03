using Geekhub.Backend.Domain.Adapters;
using Geekhub.Backend.Infrastructure.MinIoAdapter;
using Minio;

namespace Microsoft.Extensions.DependencyInjection;

public static class MinIoAdapterExtensions
{
    public static IServiceCollection AddMinIoAdapter(this IServiceCollection services, Action<MinIoAdapterOptions> configure)
    {
        var options = new MinIoAdapterOptions();
        configure(options);
        services.AddSingleton(options);

        // A região fixa evita que o SDK consulte o servidor antes de gerar URLs pré-assinadas.
        services.AddSingleton<IMinioClient>(_ => new MinioClient()
            .WithEndpoint(options.Endpoint)
            .WithCredentials(options.AccessKey, options.SecretKey)
            .WithSSL(options.UseSSL)
            .WithRegion("us-east-1")
            .Build());

        services.AddScoped<IMinioAdapter, MinioAdapter>();
        return services;
    }
}
