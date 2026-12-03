namespace Geekhub.Backend.Domain.Models;

public class MediaList
{
    public Guid Id { get; private init; } = Guid.NewGuid();
    public Guid OwnerId { get; set; }
    public required string Title { get; set; }
    public string? Description { get; set; }
    public MediaListType Type { get; set; } = MediaListType.Custom;
    public DateTime CreatedAt { get; private init; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public User Owner { get; set; } = null!;
    public ICollection<MediaListItem> Items { get; set; } = [];
    public ICollection<MediaListGuest> Guests { get; set; } = [];
}

public class MediaListItem
{
    public Guid Id { get; private init; } = Guid.NewGuid();
    public Guid MediaListId { get; set; }
    public int TmdbId { get; set; }
    public MediaType MediaType { get; set; }
    public Guid AddedByUserId { get; set; }
    public DateTime AddedAt { get; private init; } = DateTime.UtcNow;

    public MediaList MediaList { get; set; } = null!;
}

public class MediaListGuest
{
    public Guid MediaListId { get; set; }
    public Guid GuestUserId { get; set; }
    public DateTime InvitedAt { get; private init; } = DateTime.UtcNow;

    public MediaList MediaList { get; set; } = null!;
    public User GuestUser { get; set; } = null!;
}
