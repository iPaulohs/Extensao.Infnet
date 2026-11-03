using ErrorOr;
using Geekhub.Backend.Domain.Commands;
using Geekhub.Backend.Domain.Errors;
using Geekhub.Backend.Infrastructure.DatabaseAdapter;
using Microsoft.EntityFrameworkCore;

namespace Geekhub.Backend.Application.Handlers;

public static class UpdateUsernameHandler
{
    public static async Task<ErrorOr<Updated>> Handle(
        UpdateUsernameCommand command,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.Users.SingleOrDefaultAsync(
            x => x.Id == command.UserId, cancellationToken);

        if (user is null)
            return AccountErrors.NotFound;

        if (string.Equals(user.Username, command.NewUsername, StringComparison.Ordinal))
            return Result.Updated;

        // Inclui contas excluídas, assim como a criação de conta.
        var usernameInUse = await dbContext.Users.IgnoreQueryFilters()
            .AnyAsync(x => x.Username == command.NewUsername && x.Id != user.Id, cancellationToken);

        if (usernameInUse)
            return CreateAccountErrors.UsernameAlreadyExists;

        user.Username = command.NewUsername;
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Updated;
    }
}
