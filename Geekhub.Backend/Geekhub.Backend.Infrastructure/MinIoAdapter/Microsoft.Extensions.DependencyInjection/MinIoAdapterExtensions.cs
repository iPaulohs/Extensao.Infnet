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

        // Falha na inicialização em vez de lançar exceção a cada requisição que resolve o adapter.
        var missing = new[]
        {
            (nameof(options.Endpoint), options.Endpoint),
            (nameof(options.AccessKey), options.AccessKey),
            (nameof(options.SecretKey), options.SecretKey),
        }
            .Where(x => string.IsNullOrWhiteSpace(x.Item2))
            .Select(x => $"MinIoAdapterOptions:{x.Item1}")
            .ToArray();

        if (missing.Length > 0)
            throw new InvalidOperationException(
                $"Configuração do MinIO ausente: {string.Join(", ", missing)}. Consulte o readme da WebApi.");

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
