namespace Geekhub.Backend.Domain.Commands;

public record UpdateProfilePictureCommand(Guid UserId, Stream Content, long Length);

public record DeleteProfilePictureCommand(Guid UserId);
