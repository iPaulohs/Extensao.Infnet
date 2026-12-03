namespace Geekhub.EventHandler.Infrastructure.Neo4JAdapter.Microsoft.Extensions.DependencyInjection;

public class Neo4JAdapterOptions
{
    public const string SectionName = "Neo4JAdapterOptions";
    public string ConnectionString { get; set; } = string.Empty;
    public string? Username { get; set; }
    public string? Password { get; set; }
}
