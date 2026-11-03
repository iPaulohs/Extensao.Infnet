using FluentValidation;

namespace Geekhub.Backend.Domain.Commands;

public record UpdateUsernameRequest(string NewUsername);

public record UpdateUsernameCommand(Guid UserId, string NewUsername);

public class UpdateUsernameRequestValidator : AbstractValidator<UpdateUsernameRequest>
{
    public UpdateUsernameRequestValidator()
    {
        RuleFor(x => x.NewUsername)
            .NotEmpty()
            .WithMessage("O nome de usuário é obrigatório.")
            .MaximumLength(30)
            .WithMessage("O nome de usuário deve ter no máximo 30 caracteres.");
    }
}
