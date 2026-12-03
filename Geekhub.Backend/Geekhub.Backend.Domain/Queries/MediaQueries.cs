using Geekhub.Backend.Domain.Models;

namespace Geekhub.Backend.Domain.Queries;

public record GetMyMediaListsQuery(Guid UserId);

public record GetMediaListByIdQuery(Guid ListId, Guid UserId);

public record GetMediaRatingsQuery(int TmdbId, MediaType MediaType);

public record GetMyMediaRatingsQuery(Guid UserId);
