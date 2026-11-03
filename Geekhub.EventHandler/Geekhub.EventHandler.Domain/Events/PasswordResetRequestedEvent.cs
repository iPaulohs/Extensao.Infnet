namespace Geekhub.EventHandler.Domain.Events;

public record PasswordResetRequestedEvent(
    Guid Id,
    string Email,
    string FirstName
) : IEvent;
