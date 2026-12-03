using ErrorOr;
using Geekhub.Backend.Domain.Adapters;
using Geekhub.Backend.Domain.Commands;
using Geekhub.Backend.Domain.Errors;
using Geekhub.Backend.Domain.Events;
using Geekhub.Backend.Domain.Models;
using Geekhub.Backend.Domain.Queries;
using Geekhub.Backend.Domain.Results;
using Geekhub.Backend.Infrastructure.DatabaseAdapter;
using Microsoft.EntityFrameworkCore;
using Wolverine;

namespace Geekhub.Backend.Application.Handlers;

public static class MediaListHandler
{
    public static async Task<ErrorOr<MediaListDetailResult>> Handle(
        CreateMediaListCommand command,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var owner = await dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == command.OwnerId)
            .Select(u => new { u.Id, u.Username })
            .SingleOrDefaultAsync(cancellationToken);

        if (owner is null)
            return AccountErrors.NotFound;

        var list = new MediaList
        {
            OwnerId = command.OwnerId,
            Title = command.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(command.Description) ? null : command.Description.Trim(),
            Type = command.Type
        };

        dbContext.MediaLists.Add(list);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new MediaListDetailResult(
            list.Id,
            list.OwnerId,
            owner.Username,
            list.Title,
            list.Description,
            list.Type,
            list.CreatedAt,
            list.UpdatedAt,
            [],
            []);
    }

    public static async Task<ErrorOr<MediaListDetailResult>> Handle(
        UpdateMediaListCommand command,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var list = await dbContext.MediaLists
            .Include(l => l.Owner)
            .Include(l => l.Items)
            .Include(l => l.Guests)
                .ThenInclude(g => g.GuestUser)
            .SingleOrDefaultAsync(l => l.Id == command.ListId, cancellationToken);

        if (list is null)
            return MediaErrors.ListNotFound;

        if (list.OwnerId != command.UserId)
            return MediaErrors.ListOwnerOnly;

        list.Title = command.Title.Trim();
        list.Description = string.IsNullOrWhiteSpace(command.Description) ? null : command.Description.Trim();
        list.Type = command.Type;
        list.UpdatedAt = DateTime.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDetailResult(list);
    }

    public static async Task<ErrorOr<Deleted>> Handle(
        DeleteMediaListCommand command,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var list = await dbContext.MediaLists
            .SingleOrDefaultAsync(l => l.Id == command.ListId, cancellationToken);

        if (list is null)
            return MediaErrors.ListNotFound;

        if (list.OwnerId != command.UserId)
            return MediaErrors.ListOwnerOnly;

        dbContext.MediaLists.Remove(list);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Deleted;
    }

    public static async Task<ErrorOr<MediaListItemResult>> Handle(
        AddMediaListItemCommand command,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var list = await dbContext.MediaLists
            .Include(l => l.Guests)
            .SingleOrDefaultAsync(l => l.Id == command.ListId, cancellationToken);

        if (list is null)
            return MediaErrors.ListNotFound;

        if (!HasListAccess(list, command.UserId))
            return MediaErrors.ListAccessDenied;

        var alreadyExists = await dbContext.MediaListItems
            .AnyAsync(i => i.MediaListId == command.ListId
                && i.TmdbId == command.TmdbId
                && i.MediaType == command.MediaType, cancellationToken);

        if (alreadyExists)
            return MediaErrors.ItemAlreadyInList;

        var item = new MediaListItem
        {
            MediaListId = command.ListId,
            TmdbId = command.TmdbId,
            MediaType = command.MediaType,
            AddedByUserId = command.UserId
        };

        dbContext.MediaListItems.Add(item);
        list.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return new MediaListItemResult(
            item.Id,
            item.TmdbId,
            item.MediaType,
            item.AddedByUserId,
            item.AddedAt);
    }

    public static async Task<ErrorOr<Deleted>> Handle(
        RemoveMediaListItemCommand command,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var list = await dbContext.MediaLists
            .Include(l => l.Guests)
            .SingleOrDefaultAsync(l => l.Id == command.ListId, cancellationToken);

        if (list is null)
            return MediaErrors.ListNotFound;

        if (!HasListAccess(list, command.UserId))
            return MediaErrors.ListAccessDenied;

        var item = await dbContext.MediaListItems
            .SingleOrDefaultAsync(i => i.MediaListId == command.ListId
                && i.TmdbId == command.TmdbId
                && i.MediaType == command.MediaType, cancellationToken);

        if (item is null)
            return MediaErrors.ItemNotInList;

        dbContext.MediaListItems.Remove(item);
        list.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Deleted;
    }

    public static async Task<ErrorOr<SocialUserResult>> Handle(
        AddMediaListGuestCommand command,
        AppDbContext dbContext,
        INeo4JAdapter neo4JAdapter,
        IMessageBus messageBus,
        CancellationToken cancellationToken)
    {
        if (command.OwnerId == command.GuestUserId)
            return MediaErrors.CannotInviteSelf;

        var list = await dbContext.MediaLists
            .Include(l => l.Owner)
            .Include(l => l.Guests)
            .SingleOrDefaultAsync(l => l.Id == command.ListId, cancellationToken);

        if (list is null)
            return MediaErrors.ListNotFound;

        if (list.OwnerId != command.OwnerId)
            return MediaErrors.ListOwnerOnly;

        var guest = await dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == command.GuestUserId)
            .Select(u => new
            {
                u.Id,
                u.Username,
                u.DisplayName,
                u.Name,
                u.Surname,
                Email = u.Email.Value
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (guest is null)
            return SocialErrors.UserNotFound;

        if (list.Guests.Any(g => g.GuestUserId == command.GuestUserId))
            return MediaErrors.GuestAlreadyAdded;

        var areFriends = await neo4JAdapter.AreFriendsAsync(
            command.OwnerId,
            command.GuestUserId,
            cancellationToken);

        if (!areFriends)
            return MediaErrors.GuestMustBeFriend;

        dbContext.MediaListGuests.Add(new MediaListGuest
        {
            MediaListId = command.ListId,
            GuestUserId = command.GuestUserId
        });

        list.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        await messageBus.PublishAsync(new MediaListGuestAddedEvent(
            list.Id,
            list.Title,
            list.Owner.Username,
            list.Owner.DisplayName,
            guest.Id,
            guest.Email,
            guest.Name));

        return new SocialUserResult(
            guest.Id,
            guest.Username,
            guest.DisplayName,
            guest.Name,
            guest.Surname);
    }

    public static async Task<ErrorOr<Deleted>> Handle(
        RemoveMediaListGuestCommand command,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var list = await dbContext.MediaLists
            .Include(l => l.Guests)
            .SingleOrDefaultAsync(l => l.Id == command.ListId, cancellationToken);

        if (list is null)
            return MediaErrors.ListNotFound;

        if (list.OwnerId != command.OwnerId)
            return MediaErrors.ListOwnerOnly;

        var guest = list.Guests.SingleOrDefault(g => g.GuestUserId == command.GuestUserId);
        if (guest is null)
            return MediaErrors.GuestNotFound;

        dbContext.MediaListGuests.Remove(guest);
        list.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Deleted;
    }

    public static async Task<ErrorOr<IReadOnlyList<MediaListSummaryResult>>> Handle(
        GetMyMediaListsQuery query,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var lists = await dbContext.MediaLists
            .AsNoTracking()
            .Where(l => l.OwnerId == query.UserId || l.Guests.Any(g => g.GuestUserId == query.UserId))
            .OrderByDescending(l => l.UpdatedAt ?? l.CreatedAt)
            .Select(l => new MediaListSummaryResult(
                l.Id,
                l.OwnerId,
                l.Owner.Username,
                l.Title,
                l.Description,
                l.Type,
                l.Items.Count,
                l.Guests.Count,
                l.CreatedAt,
                l.UpdatedAt))
            .ToListAsync(cancellationToken);

        return lists;
    }

    public static async Task<ErrorOr<MediaListDetailResult>> Handle(
        GetMediaListByIdQuery query,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var list = await dbContext.MediaLists
            .AsNoTracking()
            .Include(l => l.Owner)
            .Include(l => l.Items)
            .Include(l => l.Guests)
                .ThenInclude(g => g.GuestUser)
            .SingleOrDefaultAsync(l => l.Id == query.ListId, cancellationToken);

        if (list is null)
            return MediaErrors.ListNotFound;

        if (!HasListAccess(list, query.UserId))
            return MediaErrors.ListAccessDenied;

        return ToDetailResult(list);
    }

    private static bool HasListAccess(MediaList list, Guid userId) =>
        list.OwnerId == userId || list.Guests.Any(g => g.GuestUserId == userId);

    private static MediaListDetailResult ToDetailResult(MediaList list) =>
        new(
            list.Id,
            list.OwnerId,
            list.Owner.Username,
            list.Title,
            list.Description,
            list.Type,
            list.CreatedAt,
            list.UpdatedAt,
            list.Items
                .OrderByDescending(i => i.AddedAt)
                .Select(i => new MediaListItemResult(
                    i.Id,
                    i.TmdbId,
                    i.MediaType,
                    i.AddedByUserId,
                    i.AddedAt))
                .ToList(),
            list.Guests
                .OrderBy(g => g.GuestUser.Username)
                .Select(g => new SocialUserResult(
                    g.GuestUser.Id,
                    g.GuestUser.Username,
                    g.GuestUser.DisplayName,
                    g.GuestUser.Name,
                    g.GuestUser.Surname))
                .ToList());
}
