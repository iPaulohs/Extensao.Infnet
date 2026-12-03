namespace Geekhub.EventHandler.Domain.Adapters;

public interface INeo4JAdapter
{
    Task EnsureUserNodeAsync(Guid userId, CancellationToken cancellationToken = default);
    Task DeleteUserNodeAsync(Guid userId, CancellationToken cancellationToken = default);
}
