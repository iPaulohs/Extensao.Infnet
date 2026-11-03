using ErrorOr;
using Geekhub.Backend.Domain.Adapters;
using Geekhub.Backend.Domain.Commands;
using Geekhub.Backend.Domain.Errors;
using Geekhub.Backend.Domain.Models;
using Geekhub.Backend.Infrastructure.DatabaseAdapter;
using Microsoft.EntityFrameworkCore;

namespace Geekhub.Backend.Application.Handlers;

public static class ResetPasswordHandler
{
    public static async Task<ErrorOr<Updated>> Handle(
        ResetPasswordCommand command,
        AppDbContext dbContext,
        IRedisAdapter cache,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.Users.SingleOrDefaultAsync(
            x => x.Email.Value == command.Email, cancellationToken);

        // Mesmo erro de código inexistente, para não revelar quais contas estão cadastradas.
        if (user is null)
            return PasswordErrors.CodeExpiredOrNotFound;

        var validation = await cache.ValidatePasswordResetCodeAsync(user.Id, command.Code);
        if (validation.IsError)
            return validation.Errors;

        user.Password = new Password(Password.HashPassword(command.NewPassword));
        await dbContext.SaveChangesAsync(cancellationToken);

        await cache.RemovePasswordResetCodeAsync(user.Id);
        return Result.Updated;
    }
}
