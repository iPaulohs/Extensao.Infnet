using ErrorOr;
using Geekhub.Backend.Domain.Adapters;
using Geekhub.Backend.Domain.Commands;
using Geekhub.Backend.Domain.Errors;
using Geekhub.Backend.Domain.Events;
using Geekhub.Backend.Domain.Queries;
using Geekhub.Backend.Domain.Results;
using Geekhub.Backend.Infrastructure.DatabaseAdapter;
using Microsoft.EntityFrameworkCore;
using Wolverine;

namespace Geekhub.Backend.Application.Handlers;

public static class SocialHandler
{
    public static async Task<ErrorOr<FollowResult>> Handle(
        FollowUserCommand command,
        AppDbContext dbContext,
        INeo4JAdapter neo4JAdapter,
        IMessageBus messageBus,
        CancellationToken cancellationToken)
    {
        if (command.FollowerId == command.TargetUserId)
            return SocialErrors.CannotFollowSelf;

        var users = await dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == command.FollowerId || u.Id == command.TargetUserId)
            .Select(u => new
            {
                u.Id,
                u.Username,
                u.DisplayName,
                u.Name,
                Email = u.Email.Value
            })
            .ToDictionaryAsync(u => u.Id, cancellationToken);

        if (!users.TryGetValue(command.FollowerId, out var follower))
            return AccountErrors.NotFound;

        if (!users.TryGetValue(command.TargetUserId, out var target))
            return SocialErrors.TargetUserNotFound;

        var (created, isMutual) = await neo4JAdapter.FollowAsync(
            command.FollowerId,
            command.TargetUserId,
            cancellationToken);

        if (!created)
            return SocialErrors.AlreadyFollowing;

        await messageBus.PublishAsync(new UserFollowedEvent(
            follower.Id,
            target.Id,
            follower.Username,
            follower.DisplayName,
            target.Email,
            target.Name,
            isMutual));

        return new FollowResult(command.FollowerId, command.TargetUserId, isMutual);
    }

    public static async Task<ErrorOr<Deleted>> Handle(
        UnfollowUserCommand command,
        AppDbContext dbContext,
        INeo4JAdapter neo4JAdapter,
        CancellationToken cancellationToken)
    {
        if (command.FollowerId == command.TargetUserId)
            return SocialErrors.CannotUnfollowSelf;

        var targetExists = await dbContext.Users
            .AsNoTracking()
            .AnyAsync(u => u.Id == command.TargetUserId, cancellationToken);

        if (!targetExists)
            return SocialErrors.TargetUserNotFound;

        var removed = await neo4JAdapter.UnfollowAsync(
            command.FollowerId,
            command.TargetUserId,
            cancellationToken);

        return removed ? Result.Deleted : SocialErrors.NotFollowing;
    }

    public static Task<ErrorOr<IReadOnlyList<SocialUserResult>>> Handle(
        GetUserFollowersQuery query,
        AppDbContext dbContext,
        INeo4JAdapter neo4JAdapter,
        CancellationToken cancellationToken) =>
        ResolveSocialUsersAsync(
            query.UserId,
            neo4JAdapter.GetFollowerIdsAsync,
            dbContext,
            cancellationToken);

    public static Task<ErrorOr<IReadOnlyList<SocialUserResult>>> Handle(
        GetUserFollowingQuery query,
        AppDbContext dbContext,
        INeo4JAdapter neo4JAdapter,
        CancellationToken cancellationToken) =>
        ResolveSocialUsersAsync(
            query.UserId,
            neo4JAdapter.GetFollowingIdsAsync,
            dbContext,
            cancellationToken);

    public static Task<ErrorOr<IReadOnlyList<SocialUserResult>>> Handle(
        GetUserFriendsQuery query,
        AppDbContext dbContext,
        INeo4JAdapter neo4JAdapter,
        CancellationToken cancellationToken) =>
        ResolveSocialUsersAsync(
            query.UserId,
            neo4JAdapter.GetFriendIdsAsync,
            dbContext,
            cancellationToken);

    private static async Task<ErrorOr<IReadOnlyList<SocialUserResult>>> ResolveSocialUsersAsync(
        Guid userId,
        Func<Guid, CancellationToken, Task<IReadOnlyList<Guid>>> fetchIds,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var userExists = await dbContext.Users
            .AsNoTracking()
            .AnyAsync(u => u.Id == userId, cancellationToken);

        if (!userExists)
            return SocialErrors.UserNotFound;

        var ids = await fetchIds(userId, cancellationToken);
        if (ids.Count == 0)
            return Array.Empty<SocialUserResult>();

        var users = await dbContext.Users
            .AsNoTracking()
            .Where(u => ids.Contains(u.Id))
            .OrderBy(u => u.Username)
            .Select(u => new SocialUserResult(
                u.Id,
                u.Username,
                u.DisplayName,
                u.Name,
                u.Surname))
            .ToListAsync(cancellationToken);

        return users;
    }
}
