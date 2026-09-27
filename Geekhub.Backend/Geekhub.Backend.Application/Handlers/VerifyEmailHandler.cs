using ErrorOr;
using Geekhub.Backend.Domain.Adapters;
using Geekhub.Backend.Domain.Commands;
using Geekhub.Backend.Domain.Errors;
using Geekhub.Backend.Infrastructure.DatabaseAdapter;
using Microsoft.EntityFrameworkCore;

namespace Geekhub.Backend.Application.Handlers;

public static class VerifyEmailHandler
{
    public static async Task<ErrorOr<Success>> Handle(
        VerifyEmailCommand command,
        AppDbContext dbContext,
        IRedisAdapter cache,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.Code))
            return VerifyEmailErrors.CodeRequired;

        if (command.Code.Length != 6 || !command.Code.All(char.IsAsciiDigit))
            return VerifyEmailErrors.InvalidCodeFormat;

        var user = await dbContext.Users.SingleOrDefaultAsync(
            x => x.Id == command.UserId, cancellationToken);
        if (user is null)
            return VerifyEmailErrors.UserNotFound;

        if (user.Email.Verified)
        {
            await cache.RemoveEmailVerificationCodeAsync(user.Id);
            return Result.Success;
        }

        var verification = await cache.ValidateEmailVerificationCodeAsync(user.Id, command.Code);
        if (verification.IsError)
            return verification.Errors;

        user.Email.Verified = true;
        user.Email.VerifiedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        
        await cache.RemoveEmailVerificationCodeAsync(user.Id);
        return Result.Success;
    }
}
