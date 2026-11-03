namespace Geekhub.Backend.Domain.Events;

public record PasswordResetRequestedEvent(
    Guid Id,
    string Email,
    string FirstName
) : IEvent;
