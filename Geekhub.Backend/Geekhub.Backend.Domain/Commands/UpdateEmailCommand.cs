using FluentValidation;

namespace Geekhub.Backend.Domain.Commands;

public record UpdateEmailRequest(string NewEmail, string CurrentPassword);

public record UpdateEmailCommand(Guid UserId, string NewEmail, string CurrentPassword);

public class UpdateEmailRequestValidator : AbstractValidator<UpdateEmailRequest>
{
    public UpdateEmailRequestValidator()
    {
        RuleFor(x => x.NewEmail)
            .NotEmpty()
            .WithMessage("O novo email é obrigatório.")
            .EmailAddress()
            .WithMessage("O novo email é inválido.");

        RuleFor(x => x.CurrentPassword)
            .NotEmpty()
            .WithMessage("A senha atual é obrigatória.");
    }
}
