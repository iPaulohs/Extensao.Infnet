using ErrorOr;

namespace Geekhub.Backend.Domain.Errors;

public static class AccountErrors
{
    public static Error NotFound => Error.NotFound(
        "Account.NotFound", "Conta não encontrada.");

    public static Error Forbidden => Error.Forbidden(
        "Account.Forbidden", "Você não tem permissão para acessar esta conta.");
}
