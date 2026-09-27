namespace Geekhub.EventHandler.Infrastructure.RedisAdapter.Microsoft.Extensions.DependencyInjection;

public class RedisAdapterOptions
{
    public const string SectionName = "RedisAdapterOptions";

    public string Configuration { get; set; } = string.Empty;
}
