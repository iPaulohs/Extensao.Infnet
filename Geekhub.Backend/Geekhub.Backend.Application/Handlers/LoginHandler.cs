using ErrorOr;
using Geekhub.Backend.Domain.Commands;
using Geekhub.Backend.Domain.Errors;
using Geekhub.Backend.Domain.Results;
using Geekhub.Backend.Domain.Services;
using Geekhub.Backend.Infrastructure.DatabaseAdapter;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace Geekhub.Backend.Application.Handlers;

public static class LoginHandler
{
    public static async Task<ErrorOr<AccountDataResult>> Handle(
        LoginCommand command,
        AppDbContext dbContext,
        IMapper mapper,
        IJwtHandlerService jwtHandler,
        CancellationToken cancellationToken)
    {
        var account = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Email.Value == command.UserIdentifier || x.Username == command.UserIdentifier,
                cancellationToken);

        if (account is null)
            return LoginErrors.InvalidCredentials;

        if (!account.Password.Verify(command.Password))
            return LoginErrors.InvalidCredentials;

        return mapper.Map<AccountDataResult>(account) with
        {
            Token = jwtHandler.GenerateToken(account)
        };
    }
}
