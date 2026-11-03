using ErrorOr;
using Geekhub.Backend.Domain.Commands;
using Geekhub.Backend.Domain.Errors;
using Geekhub.Backend.Domain.Models;
using Geekhub.Backend.Infrastructure.DatabaseAdapter;
using Microsoft.EntityFrameworkCore;

namespace Geekhub.Backend.Application.Handlers;

public static class UpdatePasswordHandler
{
    public static async Task<ErrorOr<Updated>> Handle(
        UpdatePasswordCommand command,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.Users.SingleOrDefaultAsync(
            x => x.Id == command.UserId, cancellationToken);

        if (user is null)
            return AccountErrors.NotFound;

        if (!user.Password.Verify(command.CurrentPassword))
            return PasswordErrors.InvalidCurrentPassword;

        user.Password = new Password(Password.HashPassword(command.NewPassword));
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Updated;
    }
}
