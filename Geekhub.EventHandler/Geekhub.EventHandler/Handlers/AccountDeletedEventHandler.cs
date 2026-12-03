using Geekhub.EventHandler.Domain.Adapters;
using Geekhub.EventHandler.Domain.Events;

namespace Geekhub.EventHandler.Handlers;

public class AccountDeletedEventHandler(
    ILogger<AccountDeletedEventHandler> logger,
    INeo4JAdapter neo4JAdapter)
{
    public async Task Handle(AccountDeletedEvent message, CancellationToken cancellationToken)
    {
        await neo4JAdapter.DeleteUserNodeAsync(message.Id, cancellationToken);
        logger.LogInformation("Nó do usuário {AccountId} removido do Neo4j.", message.Id);
    }
}
