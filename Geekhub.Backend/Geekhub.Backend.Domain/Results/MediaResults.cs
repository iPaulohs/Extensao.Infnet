using Geekhub.Backend.Domain.Models;

namespace Geekhub.Backend.Domain.Results;

public record MediaListSummaryResult(
    Guid Id,
    Guid OwnerId,
    string OwnerUsername,
    string Title,
    string? Description,
    MediaListType Type,
    int ItemsCount,
    int GuestsCount,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public record MediaListItemResult(
    Guid Id,
    int TmdbId,
    MediaType MediaType,
    Guid AddedByUserId,
    DateTime AddedAt);

public record MediaListDetailResult(
    Guid Id,
    Guid OwnerId,
    string OwnerUsername,
    string Title,
    string? Description,
    MediaListType Type,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    IReadOnlyList<MediaListItemResult> Items,
    IReadOnlyList<SocialUserResult> Guests);

public record MediaRatingResult(
    Guid Id,
    Guid UserId,
    string Username,
    string DisplayName,
    int TmdbId,
    MediaType MediaType,
    int Score,
    string? Comment,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public record MediaRatingsSummaryResult(
    int TmdbId,
    MediaType MediaType,
    double AverageScore,
    int TotalRatings,
    IReadOnlyList<MediaRatingResult> Ratings);

public record PersonSearchItemResult(
    int Id,
    string Name,
    string? ProfilePath,
    double Popularity);

public record PersonSearchResult(
    int Page,
    int TotalPages,
    int TotalResults,
    IReadOnlyList<PersonSearchItemResult> Results);
