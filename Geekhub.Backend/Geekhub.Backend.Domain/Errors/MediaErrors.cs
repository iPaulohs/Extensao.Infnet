using ErrorOr;

namespace Geekhub.Backend.Domain.Errors;

public static class MediaErrors
{
    public static Error ListNotFound => Error.NotFound(
        "MediaList.NotFound", "Lista de mídias não encontrada.");

    public static Error ListAccessDenied => Error.Forbidden(
        "MediaList.AccessDenied", "Você não tem permissão para acessar ou editar esta lista.");

    public static Error ListOwnerOnly => Error.Forbidden(
        "MediaList.OwnerOnly", "Apenas o criador da lista pode realizar esta ação.");

    public static Error ItemAlreadyInList => Error.Conflict(
        "MediaList.ItemAlreadyInList", "Esta mídia já está na lista.");

    public static Error ItemNotInList => Error.NotFound(
        "MediaList.ItemNotInList", "Mídia não encontrada na lista.");

    public static Error GuestMustBeFriend => Error.Forbidden(
        "MediaList.GuestMustBeFriend", "Apenas amigos mútuos podem ser adicionados como convidados.");

    public static Error CannotInviteSelf => Error.Validation(
        "MediaList.CannotInviteSelf", "Você não pode adicionar a si mesmo como convidado.");

    public static Error GuestAlreadyAdded => Error.Conflict(
        "MediaList.GuestAlreadyAdded", "Este amigo já é convidado da lista.");

    public static Error GuestNotFound => Error.NotFound(
        "MediaList.GuestNotFound", "Convidado não encontrado na lista.");

    public static Error RatingNotFound => Error.NotFound(
        "MediaRating.NotFound", "Avaliação não encontrada.");
}
