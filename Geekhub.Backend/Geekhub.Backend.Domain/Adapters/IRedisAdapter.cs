namespace Geekhub.Backend.Domain.Adapters;

using ErrorOr;

public interface IRedisAdapter
{
    Task<T?> GetOrCreateAsync<T>(string key, Func<Task<T?>> factory, TimeSpan? expiration = null);
    Task<ErrorOr<Success>> ValidateEmailVerificationCodeAsync(Guid userId, string code);
    Task RemoveEmailVerificationCodeAsync(Guid userId);
}
