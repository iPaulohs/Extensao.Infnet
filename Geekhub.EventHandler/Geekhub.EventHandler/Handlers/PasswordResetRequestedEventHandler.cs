using Geekhub.EventHandler.Domain.Adapters;
using Geekhub.EventHandler.Domain.Events;
using Geekhub.EventHandler.Domain.Models;
using System.Security.Cryptography;

namespace Geekhub.EventHandler.Handlers;

public class PasswordResetRequestedEventHandler(
    ILogger<PasswordResetRequestedEventHandler> logger,
    IRedisAdapter cache,
    IEmailAdapter emailAdapter)
{
    public async Task Handle(PasswordResetRequestedEvent message, CancellationToken cancellationToken)
    {
        var code = await cache.GetOrCreateAsync<string>(
            $"password-reset:{message.Id:N}",
            () => Task.FromResult<string?>(RandomNumberGenerator.GetInt32(1000_000).ToString("D6")),
            TimeSpan.FromMinutes(10));

        if (code is null)
            throw new InvalidOperationException("Não foi possível obter o código de recuperação.");

        await emailAdapter.SendAsync(new EmailMessage(
            message.Email,
            "Recuperação de senha do Geekhub",
            $"Olá, {message.FirstName}! Seu código de recuperação de senha é: {code}. " +
            "O código é válido por 10 minutos a partir da geração e permite até 5 tentativas. " +
            "Se você não solicitou a recuperação, ignore este email."),
            cancellationToken);

        logger.LogInformation("Email de recuperação de senha enviado para a conta {AccountId}", message.Id);
    }
}
