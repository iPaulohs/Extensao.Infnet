namespace Geekhub.EventHandler.Domain.Events;

public record UserFollowedEvent(
    Guid FollowerId,
    Guid FollowedId,
    string FollowerUsername,
    string FollowerDisplayName,
    string FollowedEmail,
    string FollowedName,
    bool IsMutual
) : IEvent;
