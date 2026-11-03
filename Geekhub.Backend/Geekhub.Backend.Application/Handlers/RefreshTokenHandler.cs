using ErrorOr;
using Geekhub.Backend.Domain.Commands;
using Geekhub.Backend.Domain.Errors;
using Geekhub.Backend.Domain.Results;
using Geekhub.Backend.Domain.Services;
using Geekhub.Backend.Infrastructure.DatabaseAdapter;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace Geekhub.Backend.Application.Handlers;

public static class RefreshTokenHandler
{
    public static async Task<ErrorOr<AccountDataResult>> Handle(
        RefreshTokenCommand command,
        AppDbContext dbContext,
        IMapper mapper,
        IJwtHandlerService jwtHandler,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.Users.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == command.UserId, cancellationToken);

        if (user is null)
            return AccountErrors.NotFound;

        return mapper.Map<AccountDataResult>(user) with
        {
            Token = jwtHandler.GenerateToken(user)
        };
    }
}
