using ErrorOr;

namespace Geekhub.Backend.Domain.Errors;

public static class PasswordErrors
{
    public static Error InvalidCurrentPassword => Error.Validation(
        "Password.InvalidCurrentPassword", "A senha atual informada está incorreta.");

    public static Error CodeRequired => Error.Validation(
        "Password.CodeRequired", "O código de recuperação é obrigatório.");

    public static Error InvalidCodeFormat => Error.Validation(
        "Password.InvalidCodeFormat", "Informe o código de recuperação de 6 dígitos.");

    public static Error InvalidCode => Error.Validation(
        "Password.InvalidCode", "O código de recuperação informado está incorreto.");

    public static Error CodeExpiredOrNotFound => Error.Validation(
        "Password.CodeExpiredOrNotFound", "O código de recuperação expirou ou não foi encontrado.");

    public static Error AttemptsExceeded => Error.Validation(
        "Password.AttemptsExceeded", "O limite de 5 tentativas de recuperação foi atingido.");
}
