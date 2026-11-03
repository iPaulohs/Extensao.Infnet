using FluentValidation;

namespace Geekhub.Backend.Domain.Commands;

public record ForgotPasswordCommand(string Email);

public class ForgotPasswordCommandValidator : AbstractValidator<ForgotPasswordCommand>
{
    public ForgotPasswordCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .WithMessage("O email é obrigatório.")
            .EmailAddress()
            .WithMessage("O email é inválido.");
    }
}
