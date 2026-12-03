using Geekhub.EventHandler.Domain.Adapters;
using Geekhub.EventHandler.Domain.Events;
using Geekhub.EventHandler.Domain.Models;
using System.Security.Cryptography;

namespace Geekhub.EventHandler.Handlers;

public class AccountCreatedEventHandler(
    ILogger<AccountCreatedEventHandler> logger,
    IRedisAdapter cache,
    IEmailAdapter emailAdapter,
    INeo4JAdapter neo4JAdapter)
{
    public async Task Handle(AccountCreatedEvent message, CancellationToken cancellationToken)
    {
        await neo4JAdapter.EnsureUserNodeAsync(message.Id, cancellationToken);
        var code = await cache.GetOrCreateAsync<string>(
            $"email-verification:{message.Id:N}",
            () => Task.FromResult<string?>(RandomNumberGenerator.GetInt32(1000_000).ToString("D6")),
            TimeSpan.FromMinutes(10));

        if (code is null)
            throw new InvalidOperationException("Não foi possível obter o código de verificação.");

        await emailAdapter.SendAsync(new EmailMessage(
            message.Email,
            "Verifique seu email no Geekhub",
            $"Olá, {message.FirstName}! Seu código de verificação é: {code}. " +
            "O código é válido por 10 minutos a partir da geração e permite até 5 tentativas."),
            cancellationToken);

        logger.LogInformation("Email de verificação enviado para a conta {AccountId}", message.Id);
    }
}
