using ErrorOr;
using Geekhub.Backend.Domain.Adapters;
using Geekhub.Backend.Domain.Errors;
using StackExchange.Redis;
using System.Text.Json;

namespace Geekhub.Backend.Infrastructure.RedisAdapter;

public class RedisAdapter(IConnectionMultiplexer connection) : IRedisAdapter
{
    private IDatabase Database => connection.GetDatabase();

    public async Task<ErrorOr<Success>> ValidateEmailVerificationCodeAsync(Guid userId, string code)
    {
        return await ValidateCodeAsync($"email-verification:{userId:N}", code) switch
        {
            1 => Result.Success,
            0 => VerifyEmailErrors.InvalidCode,
            2 => VerifyEmailErrors.CodeExpiredOrNotFound,
            3 => VerifyEmailErrors.AttemptsExceeded,
            _ => throw new InvalidOperationException("Resultado inesperado na verificação do código.")
        };
    }

    public async Task RemoveEmailVerificationCodeAsync(Guid userId)
    {
        var key = $"email-verification:{userId:N}";
        await Database.KeyDeleteAsync([key, $"{key}:attempts"]);
    }

    public async Task<ErrorOr<Success>> ValidatePasswordResetCodeAsync(Guid userId, string code)
    {
        return await ValidateCodeAsync($"password-reset:{userId:N}", code) switch
        {
            1 => Result.Success,
            0 => PasswordErrors.InvalidCode,
            2 => PasswordErrors.CodeExpiredOrNotFound,
            3 => PasswordErrors.AttemptsExceeded,
            _ => throw new InvalidOperationException("Resultado inesperado na verificação do código.")
        };
    }

    public async Task RemovePasswordResetCodeAsync(Guid userId)
    {
        var key = $"password-reset:{userId:N}";
        await Database.KeyDeleteAsync([key, $"{key}:attempts"]);
    }

    /// <summary>
    /// Valida um código temporário com limite de 5 tentativas.
    /// Retorna 1 (válido), 0 (incorreto), 2 (expirado ou inexistente) ou 3 (tentativas esgotadas).
    /// </summary>
    private async Task<int> ValidateCodeAsync(string key, string code)
    {
        const string script = """
            local value = redis.call('GET', KEYS[1])
            if not value then return 2 end
            local attempts = tonumber(redis.call('GET', KEYS[2]) or '0')
            if attempts >= 5 then return 3 end
            local ttl = redis.call('PTTL', KEYS[1])
            if ttl <= 0 then return 2 end
            local updatedAttempts = redis.call('INCR', KEYS[2])
            redis.call('PEXPIRE', KEYS[2], ttl)
            if value == ARGV[1] then return 1 end
            if updatedAttempts >= 5 then return 3 end
            return 0
            """;
        var result = await Database.ScriptEvaluateAsync(script,
            [key, $"{key}:attempts"],
            [JsonSerializer.Serialize(code)]);
        return (int)result;
    }

    public async Task<T?> GetOrCreateAsync<T>(string key, Func<Task<T?>> factory, TimeSpan? expiration = null)
    {
        var value = await Database.StringGetAsync(key);

        if (value.HasValue)
        {
            return JsonSerializer.Deserialize<T>(value.ToString());
        }

        var factoryResult = await factory();

        if (factoryResult != null)
        {
            await Database.StringSetAsync(key, JsonSerializer.Serialize(factoryResult), expiration, When.NotExists);
        }

        return factoryResult;
    }
}
