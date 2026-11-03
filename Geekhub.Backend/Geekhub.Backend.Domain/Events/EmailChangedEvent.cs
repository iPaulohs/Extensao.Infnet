namespace Geekhub.Backend.Domain.Events;

public record EmailChangedEvent(
    Guid Id,
    string Email,
    string FirstName
) : IEvent;
