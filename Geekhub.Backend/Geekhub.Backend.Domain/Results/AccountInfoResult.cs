namespace Geekhub.Backend.Domain.Results;

public record AccountInfoResult(
    Guid Id,
    string Name,
    string? Surname,
    string Username,
    string DisplayName,
    string? Bio,
    string Email
    );
