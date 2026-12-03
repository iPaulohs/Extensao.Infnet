namespace Geekhub.Backend.Domain.Events;

public record MediaListGuestAddedEvent(
    Guid ListId,
    string ListTitle,
    string OwnerUsername,
    string OwnerDisplayName,
    Guid GuestUserId,
    string GuestEmail,
    string GuestName
) : IEvent;
