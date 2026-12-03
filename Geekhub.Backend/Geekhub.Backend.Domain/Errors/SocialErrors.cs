using ErrorOr;

namespace Geekhub.Backend.Domain.Errors;

public static class SocialErrors
{
    public static Error CannotFollowSelf => Error.Validation(
        "Social.CannotFollowSelf", "Você não pode seguir a si mesmo.");

    public static Error CannotUnfollowSelf => Error.Validation(
        "Social.CannotUnfollowSelf", "Você não pode deixar de seguir a si mesmo.");

    public static Error AlreadyFollowing => Error.Conflict(
        "Social.AlreadyFollowing", "Você já segue este usuário.");

    public static Error NotFollowing => Error.NotFound(
        "Social.NotFollowing", "Você não segue este usuário.");

    public static Error TargetUserNotFound => Error.NotFound(
        "Social.TargetUserNotFound", "Usuário alvo não encontrado.");

    public static Error UserNotFound => Error.NotFound(
        "Social.UserNotFound", "Usuário não encontrado.");
}
