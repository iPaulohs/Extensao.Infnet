using ErrorOr;

namespace Geekhub.Backend.Domain.Errors;

public static class ProfileErrors
{
    public static Error PictureNotFound => Error.NotFound(
        "Profile.PictureNotFound", "A conta não possui foto de perfil.");

    public static Error PictureEmpty => Error.Validation(
        "Profile.PictureEmpty", "Envie um arquivo de imagem.");

    public static Error PictureTooLarge => Error.Validation(
        "Profile.PictureTooLarge", "A foto de perfil deve ter no máximo 5 MB.");

    public static Error InvalidPictureFormat => Error.Validation(
        "Profile.InvalidPictureFormat", "A foto de perfil deve estar no formato JPEG, PNG ou WebP.");
}
