namespace Geekhub.EventHandler.Domain.Events;

public record EmailChangedEvent(
    Guid Id,
    string Email,
    string FirstName
) : IEvent;
