using FluentValidation;

namespace Geekhub.Backend.Domain.Commands;

public record UpdatePasswordRequest(string CurrentPassword, string NewPassword);

public record UpdatePasswordCommand(Guid UserId, string CurrentPassword, string NewPassword);

public class UpdatePasswordRequestValidator : AbstractValidator<UpdatePasswordRequest>
{
    public UpdatePasswordRequestValidator()
    {
        RuleFor(x => x.CurrentPassword)
            .NotEmpty()
            .WithMessage("A senha atual é obrigatória.");

        RuleFor(x => x.NewPassword)
            .NotEmpty()
            .WithMessage("A nova senha é obrigatória.")
            .MinimumLength(6)
            .WithMessage("A nova senha deve ter pelo menos 6 caracteres.");
    }
}
