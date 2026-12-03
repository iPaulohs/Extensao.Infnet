namespace Geekhub.EventHandler.Domain.Events;

public record AccountDeletedEvent(Guid Id) : IEvent;
