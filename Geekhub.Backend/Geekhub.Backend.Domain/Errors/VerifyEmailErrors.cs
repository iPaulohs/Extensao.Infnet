using ErrorOr;

namespace Geekhub.Backend.Domain.Errors;

public static class VerifyEmailErrors
{
    public static Error UserNotFound => Error.NotFound(
        "VerifyEmail.UserNotFound", "Usuário não encontrado.");

    public static Error CodeRequired => Error.Validation(
        "VerifyEmail.CodeRequired", "O código de verificação é obrigatório.");

    public static Error InvalidCodeFormat => Error.Validation(
        "VerifyEmail.InvalidCodeFormat", "Informe o código de verificação de 6 dígitos.");

    public static Error InvalidCode => Error.Validation(
        "VerifyEmail.InvalidCode", "O código de verificação informado está incorreto.");

    public static Error CodeExpiredOrNotFound => Error.Validation(
        "VerifyEmail.CodeExpiredOrNotFound", "O código de verificação expirou ou não foi encontrado.");

    public static Error AttemptsExceeded => Error.Validation(
        "VerifyEmail.AttemptsExceeded", "O limite de 5 tentativas de verificação foi atingido.");
}
