namespace Geekhub.Backend.Domain.Queries;

public record GetAccountByIdQuery(Guid UserId);

public record GetAccountByUsernameQuery(Guid UserId, string Username);

public record GetAccountByEmailQuery(Guid UserId, string Email);

public record SearchAccountsQuery(string Term, int Limit = 10);
