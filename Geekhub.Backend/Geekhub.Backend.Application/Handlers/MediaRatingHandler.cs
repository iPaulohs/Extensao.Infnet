using ErrorOr;
using Geekhub.Backend.Domain.Adapters;
using Geekhub.Backend.Domain.Commands;
using Geekhub.Backend.Domain.Errors;
using Geekhub.Backend.Domain.Models;
using Geekhub.Backend.Domain.Queries;
using Geekhub.Backend.Domain.Results;
using Geekhub.Backend.Infrastructure.DatabaseAdapter;
using Microsoft.EntityFrameworkCore;

namespace Geekhub.Backend.Application.Handlers;

public static class MediaRatingHandler
{
    private static readonly TimeSpan RatingsCacheDuration = TimeSpan.FromMinutes(15);

    public static async Task<ErrorOr<MediaRatingResult>> Handle(
        RateMediaCommand command,
        AppDbContext dbContext,
        IRedisAdapter cache,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == command.UserId)
            .Select(u => new { u.Id, u.Username, u.DisplayName })
            .SingleOrDefaultAsync(cancellationToken);

        if (user is null)
            return AccountErrors.NotFound;

        var comment = string.IsNullOrWhiteSpace(command.Comment) ? null : command.Comment.Trim();

        var rating = await dbContext.MediaRatings
            .SingleOrDefaultAsync(r => r.UserId == command.UserId
                && r.TmdbId == command.TmdbId
                && r.MediaType == command.MediaType, cancellationToken);

        if (rating is null)
        {
            rating = new MediaRating
            {
                UserId = command.UserId,
                TmdbId = command.TmdbId,
                MediaType = command.MediaType,
                Score = command.Score,
                Comment = comment
            };
            dbContext.MediaRatings.Add(rating);
        }
        else
        {
            rating.Score = command.Score;
            rating.Comment = comment;
            rating.UpdatedAt = DateTime.UtcNow;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await cache.RemoveAsync(RatingsCacheKey(command.MediaType, command.TmdbId), cancellationToken);

        return new MediaRatingResult(
            rating.Id,
            rating.UserId,
            user.Username,
            user.DisplayName,
            rating.TmdbId,
            rating.MediaType,
            rating.Score,
            rating.Comment,
            rating.CreatedAt,
            rating.UpdatedAt);
    }

    public static async Task<ErrorOr<Deleted>> Handle(
        DeleteMediaRatingCommand command,
        AppDbContext dbContext,
        IRedisAdapter cache,
        CancellationToken cancellationToken)
    {
        var rating = await dbContext.MediaRatings
            .SingleOrDefaultAsync(r => r.UserId == command.UserId
                && r.TmdbId == command.TmdbId
                && r.MediaType == command.MediaType, cancellationToken);

        if (rating is null)
            return MediaErrors.RatingNotFound;

        dbContext.MediaRatings.Remove(rating);
        await dbContext.SaveChangesAsync(cancellationToken);
        await cache.RemoveAsync(RatingsCacheKey(command.MediaType, command.TmdbId), cancellationToken);
        return Result.Deleted;
    }

    public static async Task<ErrorOr<MediaRatingsSummaryResult>> Handle(
        GetMediaRatingsQuery query,
        AppDbContext dbContext,
        IRedisAdapter cache,
        CancellationToken cancellationToken)
    {
        var summary = await cache.GetOrCreateAsync(
            RatingsCacheKey(query.MediaType, query.TmdbId),
            async () =>
            {
                var ratings = await dbContext.MediaRatings
                    .AsNoTracking()
                    .Where(r => r.TmdbId == query.TmdbId && r.MediaType == query.MediaType)
                    .OrderByDescending(r => r.UpdatedAt ?? r.CreatedAt)
                    .Select(r => new MediaRatingResult(
                        r.Id,
                        r.UserId,
                        r.User.Username,
                        r.User.DisplayName,
                        r.TmdbId,
                        r.MediaType,
                        r.Score,
                        r.Comment,
                        r.CreatedAt,
                        r.UpdatedAt))
                    .ToListAsync(cancellationToken);

                var average = ratings.Count > 0
                    ? Math.Round(ratings.Average(r => r.Score), 2)
                    : 0d;

                return new MediaRatingsSummaryResult(
                    query.TmdbId,
                    query.MediaType,
                    average,
                    ratings.Count,
                    ratings);
            },
            RatingsCacheDuration,
            cancellationToken);

        return summary!;
    }

    private static string RatingsCacheKey(MediaType mediaType, int tmdbId) =>
        $"media:ratings:{mediaType}:{tmdbId}";

    public static async Task<ErrorOr<IReadOnlyList<MediaRatingResult>>> Handle(
        GetMyMediaRatingsQuery query,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var ratings = await dbContext.MediaRatings
            .AsNoTracking()
            .Where(r => r.UserId == query.UserId)
            .OrderByDescending(r => r.UpdatedAt ?? r.CreatedAt)
            .Select(r => new MediaRatingResult(
                r.Id,
                r.UserId,
                r.User.Username,
                r.User.DisplayName,
                r.TmdbId,
                r.MediaType,
                r.Score,
                r.Comment,
                r.CreatedAt,
                r.UpdatedAt))
            .ToListAsync(cancellationToken);

        return ratings;
    }
}
