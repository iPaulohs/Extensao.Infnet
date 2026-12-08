using ErrorOr;
using Geekhub.Backend.Domain.Adapters;
using Geekhub.Backend.Domain.Commands;
using Geekhub.Backend.Domain.Errors;
using Geekhub.Backend.Domain.Events;
using Geekhub.Backend.Infrastructure.DatabaseAdapter;
using Microsoft.EntityFrameworkCore;
using Wolverine;

namespace Geekhub.Backend.Application.Handlers;

public static class DeleteAccountHandler
{
    public static async Task<ErrorOr<Deleted>> Handle(
        DeleteAccountCommand command,
        AppDbContext dbContext,
        IRedisAdapter cache,
        IMinioAdapter storage,
        IMessageBus messageBus,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.Users.SingleOrDefaultAsync(
            x => x.Id == command.UserId, cancellationToken);

        if (user is null)
            return AccountErrors.NotFound;

        var avatarKey = user.AvatarUrl;
        user.AvatarUrl = null;
        user.DeletedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        if (avatarKey is not null)
            await storage.RemoveAsync(avatarKey, cancellationToken);

        await cache.RemoveEmailVerificationCodeAsync(user.Id);
        await cache.RemovePasswordResetCodeAsync(user.Id);
        await cache.RemoveAsync($"user:active:{user.Id:N}", cancellationToken);
        await cache.RemoveAsync($"account:info:{user.Id:N}", cancellationToken);
        await cache.RemoveAsync($"profile-pic:{user.Id:N}", cancellationToken);
        await messageBus.PublishAsync(new AccountDeletedEvent(user.Id));
        return Result.Deleted;
    }
}
