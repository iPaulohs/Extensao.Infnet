namespace Geekhub.Backend.Domain.Queries;

public record GetUserFollowersQuery(Guid UserId);

public record GetUserFollowingQuery(Guid UserId);

public record GetUserFriendsQuery(Guid UserId);
