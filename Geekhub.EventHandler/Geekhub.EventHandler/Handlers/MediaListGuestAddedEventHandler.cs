using Geekhub.EventHandler.Domain.Adapters;
using Geekhub.EventHandler.Domain.Events;
using Geekhub.EventHandler.Domain.Models;

namespace Geekhub.EventHandler.Handlers;

public class MediaListGuestAddedEventHandler(
    ILogger<MediaListGuestAddedEventHandler> logger,
    IEmailAdapter emailAdapter)
{
    public async Task Handle(MediaListGuestAddedEvent message, CancellationToken cancellationToken)
    {
        var subject = $"Você foi convidado para a lista \"{message.ListTitle}\" no Geekhub!";
        var body = $"Olá, {message.GuestName}! {message.OwnerDisplayName} (@{message.OwnerUsername}) " +
                   $"convidou você para colaborar na lista \"{message.ListTitle}\" no Geekhub.";

        await emailAdapter.SendAsync(
            new EmailMessage(message.GuestEmail, subject, body),
            cancellationToken);

        logger.LogInformation(
            "Notificação de convite para a lista {ListId} enviada para {GuestUserId}.",
            message.ListId,
            message.GuestUserId);
    }
}
