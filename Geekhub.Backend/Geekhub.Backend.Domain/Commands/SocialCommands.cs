namespace Geekhub.Backend.Domain.Commands;

public record FollowUserCommand(Guid FollowerId, Guid TargetUserId);

public record UnfollowUserCommand(Guid FollowerId, Guid TargetUserId);
