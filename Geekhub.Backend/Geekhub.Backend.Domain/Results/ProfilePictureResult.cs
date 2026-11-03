namespace Geekhub.Backend.Domain.Results;

public record ProfilePictureResult(
    string Url,
    DateTime ExpiresAt
    );
