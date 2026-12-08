namespace Geekhub.Backend.Domain.Models
{
    public class User
    {
        public Guid Id { get; private init; } = Guid.NewGuid();

        public required string Name { get; set; }

        public string? Surname { get; set; }

        public required string DisplayName { get; set; }

        public required string Username { get; set; }

        public string? Bio { get; set; }

        public string? AvatarUrl { get; set; }

        public required Email Email { get; set; }

        public required Password Password { get; set; }

        public DateTime? DeletedAt { get; set; }
    }
}
