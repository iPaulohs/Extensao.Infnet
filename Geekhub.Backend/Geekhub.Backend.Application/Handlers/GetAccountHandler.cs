using ErrorOr;
using Geekhub.Backend.Domain.Errors;
using Geekhub.Backend.Domain.Queries;
using Geekhub.Backend.Domain.Results;
using Geekhub.Backend.Infrastructure.DatabaseAdapter;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace Geekhub.Backend.Application.Handlers;

public static class GetAccountHandler
{
    public static async Task<ErrorOr<AccountInfoResult>> Handle(
        GetAccountByIdQuery query,
        AppDbContext dbContext,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.Users.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == query.UserId, cancellationToken);

        if (user is null)
            return AccountErrors.NotFound;

        return mapper.Map<AccountInfoResult>(user);
    }

    public static async Task<ErrorOr<AccountInfoResult>> Handle(
        GetAccountByUsernameQuery query,
        AppDbContext dbContext,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.Users.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == query.UserId, cancellationToken);

        if (user is null)
            return AccountErrors.NotFound;

        if (!string.Equals(user.Username, query.Username, StringComparison.Ordinal))
            return AccountErrors.Forbidden;

        return mapper.Map<AccountInfoResult>(user);
    }

    public static async Task<ErrorOr<AccountInfoResult>> Handle(
        GetAccountByEmailQuery query,
        AppDbContext dbContext,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.Users.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == query.UserId, cancellationToken);

        if (user is null)
            return AccountErrors.NotFound;

        if (!string.Equals(user.Email.Value, query.Email, StringComparison.OrdinalIgnoreCase))
            return AccountErrors.Forbidden;

        return mapper.Map<AccountInfoResult>(user);
    }
}
