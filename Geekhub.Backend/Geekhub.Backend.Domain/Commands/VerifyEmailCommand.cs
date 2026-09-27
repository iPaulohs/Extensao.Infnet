using FluentValidation;

using Geekhub.Backend.Domain.Errors;

namespace Geekhub.Backend.Domain.Commands;

public record VerifyEmailRequest(string Code);

public record VerifyEmailCommand(Guid UserId, string Code);

public class VerifyEmailRequestValidator : AbstractValidator<VerifyEmailRequest>
{
    public VerifyEmailRequestValidator()
    {
        RuleFor(x => x.Code)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode(VerifyEmailErrors.CodeRequired.Code)
            .WithMessage(VerifyEmailErrors.CodeRequired.Description)
            .Matches("\\A[0-9]{6}\\z")
            .WithErrorCode(VerifyEmailErrors.InvalidCodeFormat.Code)
            .WithMessage(VerifyEmailErrors.InvalidCodeFormat.Description);
    }
}
