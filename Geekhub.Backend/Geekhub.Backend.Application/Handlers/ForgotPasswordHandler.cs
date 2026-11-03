using ErrorOr;
using Geekhub.Backend.Domain.Commands;
using Geekhub.Backend.Domain.Events;
using Geekhub.Backend.Infrastructure.DatabaseAdapter;
using Microsoft.EntityFrameworkCore;
using Wolverine;

namespace Geekhub.Backend.Application.Handlers;

public static class ForgotPasswordHandler
{
    public static async Task<ErrorOr<Success>> Handle(
        ForgotPasswordCommand command,
        AppDbContext dbContext,
        IMessageBus messageBus,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.Users.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Email.Value == command.Email, cancellationToken);

        // Retorna sucesso mesmo quando o email não existe, para não revelar quais contas estão cadastradas.
        if (user is null)
            return Result.Success;

        await messageBus.PublishAsync(new PasswordResetRequestedEvent(
            user.Id,
            user.Email.Value,
            user.Name
        ));

        return Result.Success;
    }
}
