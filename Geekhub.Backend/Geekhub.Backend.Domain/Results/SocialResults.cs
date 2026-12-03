namespace Geekhub.Backend.Domain.Results;

public record SocialUserResult(
    Guid Id,
    string Username,
    string DisplayName,
    string Name,
    string? Surname);

public record FollowResult(
    Guid FollowerId,
    Guid FollowedId,
    bool IsMutual);
