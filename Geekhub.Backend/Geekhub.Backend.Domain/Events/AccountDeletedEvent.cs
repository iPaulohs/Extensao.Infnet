namespace Geekhub.Backend.Domain.Events;

public record AccountDeletedEvent(Guid Id) : IEvent;
