using Geekhub.EventHandler.Domain.Adapters;
using Geekhub.EventHandler.Infrastructure.Neo4JAdapter.Microsoft.Extensions.DependencyInjection;
using Neo4j.Driver;

namespace Geekhub.EventHandler.Infrastructure.Neo4JAdapter;

public sealed class Neo4JAdapter : INeo4JAdapter, IAsyncDisposable, IDisposable
{
    private readonly IDriver _driver;

    public Neo4JAdapter(Neo4JAdapterOptions options)
    {
        _driver = CreateDriver(options);
    }

    public async Task EnsureUserNodeAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        const string cypher = "MERGE (:User { id: $userId })";

        await using var session = _driver.AsyncSession();
        var cursor = await session.RunAsync(cypher, new { userId = userId.ToString("D") });
        await cursor.ConsumeAsync();
    }

    public async Task DeleteUserNodeAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        const string cypher = "MATCH (u:User { id: $userId }) DETACH DELETE u";

        await using var session = _driver.AsyncSession();
        var cursor = await session.RunAsync(cypher, new { userId = userId.ToString("D") });
        await cursor.ConsumeAsync();
    }

    private static IDriver CreateDriver(Neo4JAdapterOptions options)
    {
        var uriBuilder = new UriBuilder(options.ConnectionString);
        var username = options.Username;
        var password = options.Password;

        if (!string.IsNullOrEmpty(uriBuilder.UserName))
        {
            username = Uri.UnescapeDataString(uriBuilder.UserName);
            password = Uri.UnescapeDataString(uriBuilder.Password);
            uriBuilder.UserName = string.Empty;
            uriBuilder.Password = string.Empty;
        }

        var auth = !string.IsNullOrWhiteSpace(username)
            ? AuthTokens.Basic(username, password ?? string.Empty)
            : AuthTokens.None;

        return GraphDatabase.Driver(uriBuilder.Uri, auth);
    }

    public ValueTask DisposeAsync() => _driver.DisposeAsync();

    public void Dispose() => _driver.Dispose();
}
