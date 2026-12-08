using ErrorOr;
using Geekhub.Backend.Domain.Adapters;
using Geekhub.Backend.Domain.Commands;
using Geekhub.Backend.Domain.Errors;
using Geekhub.Backend.Domain.Queries;
using Geekhub.Backend.Domain.Results;
using Geekhub.Backend.Infrastructure.DatabaseAdapter;
using Microsoft.EntityFrameworkCore;

namespace Geekhub.Backend.Application.Handlers;

public static class ProfilePictureHandler
{
    private const long MaxPictureSize = 5 * 1024 * 1024;
    private static readonly TimeSpan UrlExpiration = TimeSpan.FromHours(1);
    private static readonly TimeSpan UrlCacheExpiration = TimeSpan.FromMinutes(50);

    public static async Task<ErrorOr<Updated>> Handle(
        UpdateProfilePictureCommand command,
        AppDbContext dbContext,
        IMinioAdapter storage,
        IRedisAdapter cache,
        CancellationToken cancellationToken)
    {
        if (command.Length == 0)
            return ProfileErrors.PictureEmpty;

        if (command.Length > MaxPictureSize)
            return ProfileErrors.PictureTooLarge;

        var user = await dbContext.Users.SingleOrDefaultAsync(
            x => x.Id == command.UserId, cancellationToken);

        if (user is null)
            return AccountErrors.NotFound;

        using var content = new MemoryStream();
        await command.Content.CopyToAsync(content, cancellationToken);

        var format = DetectImageFormat(content.GetBuffer().AsSpan(0, (int)content.Length));
        if (format is null)
            return ProfileErrors.InvalidPictureFormat;

        var objectKey = $"avatars/{user.Id:N}/{Guid.NewGuid():N}.{format.Value.Extension}";

        content.Position = 0;
        await storage.UploadAsync(objectKey, content, content.Length, format.Value.ContentType, cancellationToken);

        var previousObjectKey = user.AvatarUrl;
        user.AvatarUrl = objectKey;
        await dbContext.SaveChangesAsync(cancellationToken);

        if (previousObjectKey is not null)
            await storage.RemoveAsync(previousObjectKey, cancellationToken);

        await cache.RemoveAsync($"profile-pic:{user.Id:N}", cancellationToken);

        return Result.Updated;
    }

    public static async Task<ErrorOr<ProfilePictureResult>> Handle(
        GetProfilePictureQuery query,
        AppDbContext dbContext,
        IMinioAdapter storage,
        IRedisAdapter cache,
        CancellationToken cancellationToken)
    {
        var result = await cache.GetOrCreateAsync<ProfilePictureResult>(
            $"profile-pic:{query.UserId:N}",
            async () =>
            {
                var user = await dbContext.Users.AsNoTracking()
                    .SingleOrDefaultAsync(x => x.Id == query.UserId, cancellationToken);

                if (user?.AvatarUrl is null)
                    return null;

                var expiresAt = DateTime.UtcNow.Add(UrlExpiration);
                var url = await storage.GetPresignedUrlAsync(user.AvatarUrl, UrlExpiration);

                return new ProfilePictureResult(url, expiresAt);
            },
            UrlCacheExpiration,
            cancellationToken);

        return result is null ? ProfileErrors.PictureNotFound : result;
    }

    public static async Task<ErrorOr<Deleted>> Handle(
        DeleteProfilePictureCommand command,
        AppDbContext dbContext,
        IMinioAdapter storage,
        IRedisAdapter cache,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.Users.SingleOrDefaultAsync(
            x => x.Id == command.UserId, cancellationToken);

        if (user is null)
            return AccountErrors.NotFound;

        if (user.AvatarUrl is null)
            return ProfileErrors.PictureNotFound;

        var objectKey = user.AvatarUrl;
        user.AvatarUrl = null;
        await dbContext.SaveChangesAsync(cancellationToken);

        await storage.RemoveAsync(objectKey, cancellationToken);
        await cache.RemoveAsync($"profile-pic:{user.Id:N}", cancellationToken);
        return Result.Deleted;
    }

    private static (string ContentType, string Extension)? DetectImageFormat(ReadOnlySpan<byte> data)
    {
        if (data.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]))
            return ("image/jpeg", "jpg");

        if (data.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
            return ("image/png", "png");

        if (data.Length >= 12 && data[..4].SequenceEqual("RIFF"u8) && data[8..12].SequenceEqual("WEBP"u8))
            return ("image/webp", "webp");

        return null;
    }
}
