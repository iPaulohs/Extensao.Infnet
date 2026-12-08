using Geekhub.Backend.Domain.Adapters;
using Microsoft.Extensions.DependencyInjection;
using Neo4j.Driver;

namespace Geekhub.Backend.Infrastructure.Neo4JAdapter;

public sealed class Neo4JAdapter : INeo4JAdapter, IAsyncDisposable, IDisposable
{
    private readonly IDriver _driver;

    public Neo4JAdapter(Neo4JAdapterOptions options)
    {
        _driver = CreateDriver(options);
    }

    public async Task<(bool Created, bool IsMutual)> FollowAsync(
        Guid followerId,
        Guid followedId,
        CancellationToken cancellationToken = default)
    {
        const string cypher = """
            MERGE (a:User { id: $followerId })
            MERGE (b:User { id: $followedId })
            WITH a, b
            OPTIONAL MATCH (a)-[existing:FOLLOWS]->(b)
            WITH a, b, existing IS NULL AS wasCreated
            MERGE (a)-[r:FOLLOWS]->(b)
            ON CREATE SET r.createdAt = datetime()
            RETURN wasCreated AS created, EXISTS { (b)-[:FOLLOWS]->(a) } AS isMutual
            """;

        await using var session = _driver.AsyncSession();
        var cursor = await session.RunAsync(cypher, new
        {
            followerId = followerId.ToString("D"),
            followedId = followedId.ToString("D")
        });

        var record = await cursor.SingleAsync(cancellationToken);
        return (record["created"].As<bool>(), record["isMutual"].As<bool>());
    }

    public async Task<bool> UnfollowAsync(
        Guid followerId,
        Guid followedId,
        CancellationToken cancellationToken = default)
    {
        const string cypher = """
            MATCH (a:User { id: $followerId })-[r:FOLLOWS]->(b:User { id: $followedId })
            DELETE r
            RETURN COUNT(r) > 0 AS removed
            """;

        await using var session = _driver.AsyncSession();
        var cursor = await session.RunAsync(cypher, new
        {
            followerId = followerId.ToString("D"),
            followedId = followedId.ToString("D")
        });

        var record = await cursor.SingleAsync(cancellationToken);
        return record["removed"].As<bool>();
    }

    public Task<IReadOnlyList<Guid>> GetFollowingIdsAsync(
        Guid userId,
        CancellationToken cancellationToken = default) =>
        ReadUserIdsAsync(
            "MATCH (:User { id: $userId })-[:FOLLOWS]->(u:User) RETURN u.id AS id",
            userId,
            cancellationToken);

    public Task<IReadOnlyList<Guid>> GetFollowerIdsAsync(
        Guid userId,
        CancellationToken cancellationToken = default) =>
        ReadUserIdsAsync(
            "MATCH (u:User)-[:FOLLOWS]->(:User { id: $userId }) RETURN u.id AS id",
            userId,
            cancellationToken);

    public Task<IReadOnlyList<Guid>> GetFriendIdsAsync(
        Guid userId,
        CancellationToken cancellationToken = default) =>
        ReadUserIdsAsync(
            "MATCH (:User { id: $userId })-[:FOLLOWS]->(u:User)-[:FOLLOWS]->(:User { id: $userId }) RETURN u.id AS id",
            userId,
            cancellationToken);

    public async Task<bool> AreFriendsAsync(
        Guid userAId,
        Guid userBId,
        CancellationToken cancellationToken = default)
    {
        const string cypher = """
            RETURN EXISTS {
                (:User { id: $userAId })-[:FOLLOWS]->(:User { id: $userBId })-[:FOLLOWS]->(:User { id: $userAId })
            } AS areFriends
            """;

        await using var session = _driver.AsyncSession();
        var cursor = await session.RunAsync(cypher, new
        {
            userAId = userAId.ToString("D"),
            userBId = userBId.ToString("D")
        });

        var record = await cursor.SingleAsync(cancellationToken);
        return record["areFriends"].As<bool>();
    }

    private async Task<IReadOnlyList<Guid>> ReadUserIdsAsync(
        string cypher,
        Guid userId,
        CancellationToken cancellationToken)
    {
        await using var session = _driver.AsyncSession();
        var cursor = await session.RunAsync(cypher, new { userId = userId.ToString("D") });

        var ids = new List<Guid>();
        while (await cursor.FetchAsync())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (Guid.TryParse(cursor.Current["id"].As<string>(), out var id))
                ids.Add(id);
        }

        return ids;
    }

    private static IDriver CreateDriver(Neo4JAdapterOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.ConnectionString))
            throw new InvalidOperationException("Configure Neo4JAdapterOptions:ConnectionString.");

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
