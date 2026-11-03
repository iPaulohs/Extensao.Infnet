namespace Geekhub.Backend.Domain.Adapters;

using ErrorOr;

public interface IRedisAdapter
{
    Task<T?> GetOrCreateAsync<T>(string key, Func<Task<T?>> factory, TimeSpan? expiration = null);
    Task<ErrorOr<Success>> ValidateEmailVerificationCodeAsync(Guid userId, string code);
    Task RemoveEmailVerificationCodeAsync(Guid userId);
    Task<ErrorOr<Success>> ValidatePasswordResetCodeAsync(Guid userId, string code);
    Task RemovePasswordResetCodeAsync(Guid userId);
}
