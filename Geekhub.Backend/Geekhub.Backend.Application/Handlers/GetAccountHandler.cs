using ErrorOr;
using Geekhub.Backend.Domain.Adapters;
using Geekhub.Backend.Domain.Errors;
using Geekhub.Backend.Domain.Queries;
using Geekhub.Backend.Domain.Results;
using Geekhub.Backend.Infrastructure.DatabaseAdapter;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace Geekhub.Backend.Application.Handlers;

public static class GetAccountHandler
{
    private static readonly TimeSpan AccountInfoCacheDuration = TimeSpan.FromMinutes(10);

    public static async Task<ErrorOr<AccountInfoResult>> Handle(
        GetAccountByIdQuery query,
        AppDbContext dbContext,
        IMapper mapper,
        IRedisAdapter cache,
        CancellationToken cancellationToken)
    {
        var result = await cache.GetOrCreateAsync<AccountInfoResult>(
            $"account:info:{query.UserId:N}",
            async () =>
            {
                var user = await dbContext.Users.AsNoTracking()
                    .SingleOrDefaultAsync(x => x.Id == query.UserId, cancellationToken);

                return user is null ? null : mapper.Map<AccountInfoResult>(user);
            },
            AccountInfoCacheDuration,
            cancellationToken);

        return result is null ? AccountErrors.NotFound : result;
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

    public static async Task<ErrorOr<IReadOnlyList<SocialUserResult>>> Handle(
        SearchAccountsQuery query,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var term = query.Term?.Trim();
        if (string.IsNullOrWhiteSpace(term))
            return Array.Empty<SocialUserResult>();

        var limit = Math.Clamp(query.Limit, 1, 50);
        var pattern = $"%{term}%";

        var users = await dbContext.Users
            .AsNoTracking()
            .Where(x => EF.Functions.ILike(x.Username, pattern)
                || EF.Functions.ILike(x.DisplayName, pattern)
                || EF.Functions.ILike(x.Name, pattern))
            .OrderBy(x => x.Username)
            .Take(limit)
            .Select(x => new SocialUserResult(
                x.Id,
                x.Username,
                x.DisplayName,
                x.Name,
                x.Surname))
            .ToListAsync(cancellationToken);

        return users;
    }
}
