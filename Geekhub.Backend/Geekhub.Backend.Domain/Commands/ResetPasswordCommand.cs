using FluentValidation;

using Geekhub.Backend.Domain.Errors;

namespace Geekhub.Backend.Domain.Commands;

public record ResetPasswordCommand(string Email, string Code, string NewPassword);

public class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .WithMessage("O email é obrigatório.")
            .EmailAddress()
            .WithMessage("O email é inválido.");

        RuleFor(x => x.Code)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode(PasswordErrors.CodeRequired.Code)
            .WithMessage(PasswordErrors.CodeRequired.Description)
            .Matches("\\A[0-9]{6}\\z")
            .WithErrorCode(PasswordErrors.InvalidCodeFormat.Code)
            .WithMessage(PasswordErrors.InvalidCodeFormat.Description);

        RuleFor(x => x.NewPassword)
            .NotEmpty()
            .WithMessage("A nova senha é obrigatória.")
            .MinimumLength(6)
            .WithMessage("A nova senha deve ter pelo menos 6 caracteres.");
    }
}
