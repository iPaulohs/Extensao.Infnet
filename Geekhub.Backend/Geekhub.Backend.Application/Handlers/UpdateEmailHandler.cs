using ErrorOr;
using Geekhub.Backend.Domain.Adapters;
using Geekhub.Backend.Domain.Commands;
using Geekhub.Backend.Domain.Errors;
using Geekhub.Backend.Domain.Events;
using Geekhub.Backend.Domain.Models;
using Geekhub.Backend.Infrastructure.DatabaseAdapter;
using Microsoft.EntityFrameworkCore;
using Wolverine;

namespace Geekhub.Backend.Application.Handlers;

public static class UpdateEmailHandler
{
    public static async Task<ErrorOr<Updated>> Handle(
        UpdateEmailCommand command,
        AppDbContext dbContext,
        IRedisAdapter cache,
        IMessageBus messageBus,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.Users.SingleOrDefaultAsync(
            x => x.Id == command.UserId, cancellationToken);

        if (user is null)
            return AccountErrors.NotFound;

        if (!user.Password.Verify(command.CurrentPassword))
            return PasswordErrors.InvalidCurrentPassword;

        if (string.Equals(user.Email.Value, command.NewEmail, StringComparison.OrdinalIgnoreCase))
            return Result.Updated;

        // Inclui contas excluídas, assim como a criação de conta.
        var emailInUse = await dbContext.Users.IgnoreQueryFilters()
            .AnyAsync(x => x.Email.Value == command.NewEmail && x.Id != user.Id, cancellationToken);

        if (emailInUse)
            return CreateAccountErrors.EmailAlreadyExists;

        user.Email = new Email(command.NewEmail);
        await dbContext.SaveChangesAsync(cancellationToken);

        // Descarta o código pendente do email antigo para que um novo seja gerado para o endereço novo.
        await cache.RemoveEmailVerificationCodeAsync(user.Id);

        await messageBus.PublishAsync(new EmailChangedEvent(
            user.Id,
            user.Email.Value,
            user.Name
        ));

        return Result.Updated;
    }
}
