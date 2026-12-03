using FluentValidation;
using Geekhub.Backend.Domain.Models;

namespace Geekhub.Backend.Domain.Commands;

public record CreateMediaListRequest(
    string Title,
    string? Description,
    MediaListType Type = MediaListType.Custom);

public class CreateMediaListRequestValidator : AbstractValidator<CreateMediaListRequest>
{
    public CreateMediaListRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("O título da lista é obrigatório.")
            .MaximumLength(100).WithMessage("O título da lista deve ter no máximo 100 caracteres.");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("A descrição da lista deve ter no máximo 500 caracteres.");

        RuleFor(x => x.Type)
            .IsInEnum().WithMessage("Tipo de lista inválido.");
    }
}

public record CreateMediaListCommand(
    Guid OwnerId,
    string Title,
    string? Description,
    MediaListType Type);

public record UpdateMediaListRequest(
    string Title,
    string? Description,
    MediaListType Type);

public class UpdateMediaListRequestValidator : AbstractValidator<UpdateMediaListRequest>
{
    public UpdateMediaListRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("O título da lista é obrigatório.")
            .MaximumLength(100).WithMessage("O título da lista deve ter no máximo 100 caracteres.");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("A descrição da lista deve ter no máximo 500 caracteres.");

        RuleFor(x => x.Type)
            .IsInEnum().WithMessage("Tipo de lista inválido.");
    }
}

public record UpdateMediaListCommand(
    Guid ListId,
    Guid UserId,
    string Title,
    string? Description,
    MediaListType Type);

public record DeleteMediaListCommand(Guid ListId, Guid UserId);

public record AddMediaListItemRequest(int TmdbId, MediaType MediaType);

public class AddMediaListItemRequestValidator : AbstractValidator<AddMediaListItemRequest>
{
    public AddMediaListItemRequestValidator()
    {
        RuleFor(x => x.TmdbId)
            .GreaterThan(0).WithMessage("O identificador do TMDB deve ser maior que zero.");

        RuleFor(x => x.MediaType)
            .IsInEnum().WithMessage("Tipo de mídia inválido.");
    }
}

public record AddMediaListItemCommand(
    Guid ListId,
    Guid UserId,
    int TmdbId,
    MediaType MediaType);

public record RemoveMediaListItemCommand(
    Guid ListId,
    Guid UserId,
    int TmdbId,
    MediaType MediaType);

public record AddMediaListGuestCommand(Guid ListId, Guid OwnerId, Guid GuestUserId);

public record RemoveMediaListGuestCommand(Guid ListId, Guid OwnerId, Guid GuestUserId);
