using FluentValidation;
using Geekhub.Backend.Domain.Models;

namespace Geekhub.Backend.Domain.Commands;

public record RateMediaRequest(int Score, string? Comment);

public class RateMediaRequestValidator : AbstractValidator<RateMediaRequest>
{
    public RateMediaRequestValidator()
    {
        RuleFor(x => x.Score)
            .InclusiveBetween(1, 10)
            .WithMessage("A nota deve estar entre 1 e 10.");

        RuleFor(x => x.Comment)
            .MaximumLength(1000)
            .WithMessage("O comentário deve ter no máximo 1000 caracteres.");
    }
}

public record RateMediaCommand(
    Guid UserId,
    int TmdbId,
    MediaType MediaType,
    int Score,
    string? Comment);

public record DeleteMediaRatingCommand(
    Guid UserId,
    int TmdbId,
    MediaType MediaType);
