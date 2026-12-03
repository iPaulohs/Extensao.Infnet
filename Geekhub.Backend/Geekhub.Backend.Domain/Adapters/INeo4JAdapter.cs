namespace Geekhub.Backend.Domain.Adapters;

public interface INeo4JAdapter
{
    Task<(bool Created, bool IsMutual)> FollowAsync(Guid followerId, Guid followedId, CancellationToken cancellationToken = default);
    Task<bool> UnfollowAsync(Guid followerId, Guid followedId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Guid>> GetFollowingIdsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Guid>> GetFollowerIdsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Guid>> GetFriendIdsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<bool> AreFriendsAsync(Guid userAId, Guid userBId, CancellationToken cancellationToken = default);
}
