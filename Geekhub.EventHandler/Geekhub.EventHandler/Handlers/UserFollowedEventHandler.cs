using Geekhub.EventHandler.Domain.Adapters;
using Geekhub.EventHandler.Domain.Events;
using Geekhub.EventHandler.Domain.Models;

namespace Geekhub.EventHandler.Handlers;

public class UserFollowedEventHandler(
    ILogger<UserFollowedEventHandler> logger,
    IEmailAdapter emailAdapter)
{
    public async Task Handle(UserFollowedEvent message, CancellationToken cancellationToken)
    {
        var subject = message.IsMutual
            ? $"{message.FollowerDisplayName} seguiu você de volta no Geekhub!"
            : $"{message.FollowerDisplayName} começou a seguir você no Geekhub!";

        var body = message.IsMutual
            ? $"Olá, {message.FollowedName}! {message.FollowerDisplayName} (@{message.FollowerUsername}) seguiu você de volta. Agora vocês são amigos no Geekhub!"
            : $"Olá, {message.FollowedName}! {message.FollowerDisplayName} (@{message.FollowerUsername}) começou a seguir você no Geekhub.";

        await emailAdapter.SendAsync(
            new EmailMessage(message.FollowedEmail, subject, body),
            cancellationToken);

        logger.LogInformation(
            "Notificação de seguidor enviada para {FollowedId} (seguidor: {FollowerId}, mútuo: {IsMutual}).",
            message.FollowedId,
            message.FollowerId,
            message.IsMutual);
    }
}
