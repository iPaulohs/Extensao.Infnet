namespace Geekhub.Backend.Domain.Models;

public class MediaRating
{
    public Guid Id { get; private init; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public int TmdbId { get; set; }
    public MediaType MediaType { get; set; }
    public int Score { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; private init; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public User User { get; set; } = null!;
}
