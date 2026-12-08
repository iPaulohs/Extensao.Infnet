using ErrorOr;
using Geekhub.Backend.Domain.Adapters;
using Geekhub.Backend.Domain.Commands;
using DomainMediaType = Geekhub.Backend.Domain.Models.MediaType;
using Geekhub.Backend.Domain.Queries;
using Geekhub.Backend.Domain.Results;
using Geekhub.Backend.WebApi.Extensions;
using Geekhub.Backend.WebApi.Filters;
using MapsterMapper;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TMDbLib.Client;
using TMDbLib.Objects.General;
using TMDbLib.Objects.Movies;
using TMDbLib.Objects.People;
using TMDbLib.Objects.Search;
using TMDbLib.Objects.Trending;
using TMDbLib.Objects.TvShows;
using Wolverine;

namespace Geekhub.Backend.WebApi.Routes;

public static class MediaController
{
    private record MediaControllerServices(
    [FromServices] IMapper Mapper,
    [FromServices] TMDbClient TmdbClient,
    [FromServices] IRedisAdapter RedisAdapter);

    private record MediaRatingServices(
        [FromServices] IMessageBus MessageBus,
        ClaimsPrincipal Claims);

    private static readonly TimeSpan Duration7Days = TimeSpan.FromDays(7);
    private static readonly TimeSpan Duration1Hour = TimeSpan.FromHours(1);
    private static readonly TimeSpan Duration15Minutes = TimeSpan.FromMinutes(15);

    public static void MapMediaController(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/media")
            .WithTags("Media")
            .WithDescription("Operações relacionadas às mídias do TMDB");

        group.MapGet("/movie/{term}/search", async Task<IResult> (string term, [AsParameters] MediaControllerServices services) =>
        {
            var normalized = term.Trim().ToLowerInvariant();
            return Results.Ok(await services
                .RedisAdapter
                .GetOrCreateAsync($"movie:search:{normalized}", () => services
                    .TmdbClient
                    .SearchMovieAsync(term), Duration15Minutes));
        })
            .WithName("GetMovieByTitle")
            .WithSummary("Obtém um filme pelo título")
            .WithDescription("Retorna os dados de um filme correspondente ao termo informado.")
            .Produces<SearchContainer<SearchMovie>?>(StatusCodes.Status200OK);

        group.MapGet("/movie/{id:int}/id", async Task<IResult> (int id, [AsParameters] MediaControllerServices services) =>
        {
            return Results.Ok(await services
                .RedisAdapter
                .GetOrCreateAsync($"movie:{id}", () => services
                    .TmdbClient
                    .GetMovieAsync(id), Duration7Days));
        })
            .WithName("GetMovieById")
            .WithSummary("Obtém um filme pelo ID")
            .WithDescription("Retorna os dados do filme correspondente ao Id informado.")
            .Produces<Movie?>(StatusCodes.Status200OK);

        group.MapGet("/tv/{term}/search", async Task<IResult> (string term, [AsParameters] MediaControllerServices services) =>
        {
            var normalized = term.Trim().ToLowerInvariant();
            return Results.Ok(await services
                .RedisAdapter
                .GetOrCreateAsync($"tv:search:{normalized}", () => services
                    .TmdbClient
                    .SearchTvShowAsync(term), Duration15Minutes));
        })
            .WithName("GetTVShowByTitle")
            .WithSummary("Obtém uma série de TV pelo título")
            .WithDescription("Retorna os dados da série de TV correspondente ao termo informado.")
            .Produces<SearchContainer<SearchTv>?>(StatusCodes.Status200OK);

        group.MapGet("/tv/{id:int}/id", async Task<IResult> (int id, [AsParameters] MediaControllerServices services) =>
        {
            return Results.Ok(await services
                .RedisAdapter
                .GetOrCreateAsync($"tv:{id}", () => services
                    .TmdbClient
                    .GetTvShowAsync(id), Duration7Days));
        })
            .WithName("GetTVShowById")
            .WithSummary("Obtém uma série de TV pelo ID")
            .WithDescription("Retorna os dados da série de TV correspondente ao Id informado.")
            .Produces<TvShow?>(StatusCodes.Status200OK);

        group.MapGet("/tv/{id:int}/season/{seasonNumber:int}/episode/{episodeNumber:int}", async Task<IResult> (int id, int seasonNumber, int episodeNumber, [AsParameters] MediaControllerServices services) =>
        {
            return Results.Ok(await services
                .RedisAdapter
                .GetOrCreateAsync($"tv:{id}:{seasonNumber}:{episodeNumber}", () => services
                    .TmdbClient
                    .GetTvEpisodeAsync(id, seasonNumber, episodeNumber), Duration7Days));
        })
            .WithName("GetTVEpisodeById")
            .WithSummary("Obtém um episódio de uma série de TV pelo ID")
            .WithDescription("Retorna os dados do episódio correspondente ao Id da série, número da temporada e número do episódio informados.")
            .Produces<TvEpisode?>(StatusCodes.Status200OK);

        group.MapGet("/tv/{id:int}/season/{seasonNumber:int}", async Task<IResult> (int id, int seasonNumber, [AsParameters] MediaControllerServices services) =>
        {
            return Results.Ok(await services
                .RedisAdapter
                .GetOrCreateAsync($"tv:{id}:{seasonNumber}", () => services
                    .TmdbClient
                    .GetTvSeasonAsync(id, seasonNumber), Duration7Days));
        })
            .WithName("GetTVSeasonById")
            .WithSummary("Obtém uma temporada de uma série de TV pelo ID")
            .WithDescription("Retorna os dados da temporada correspondente ao Id da série e número da temporada informados.")
            .Produces<TvSeason?>(StatusCodes.Status200OK);

        group.MapGet("/person/{term}/search", async Task<IResult> (string term, [AsParameters] MediaControllerServices services) =>
        {
            var normalized = term.Trim().ToLowerInvariant();
            return Results.Ok(await services
                .RedisAdapter
                .GetOrCreateAsync($"person:search:dto:{normalized}", async () =>
                {
                    var response = await services.TmdbClient.SearchPersonAsync(term);
                    if (response is null)
                        return null;

                    return new PersonSearchResult(
                        response.Page,
                        response.TotalPages,
                        response.TotalResults,
                        (response.Results ?? [])
                            .Select(p => new PersonSearchItemResult(
                                p.Id,
                                p.Name ?? string.Empty,
                                p.ProfilePath,
                                p.Popularity))
                            .ToList());
                }, Duration15Minutes));
        })
            .WithName("GetPersonByName")
            .WithSummary("Obtém uma pessoa pelo nome")
            .WithDescription("Retorna os dados de uma pessoa correspondente ao termo informado.")
            .Produces<PersonSearchResult?>();

        group.MapGet("/person/{id:int}/id", async Task<IResult> (int id, [AsParameters] MediaControllerServices services) =>
        {
            return Results.Ok(await services
                .RedisAdapter
                .GetOrCreateAsync($"person:{id}", () => services
                    .TmdbClient
                    .GetPersonAsync(id), Duration7Days));
        })
            .WithName("GetPersonById")
            .WithSummary("Obtém uma pessoa pelo ID")
            .WithDescription("Retorna os dados da pessoa correspondente ao Id informado.")
            .Produces<Person?>();

        group.MapGet("/trends/movies", async Task<IResult> ([AsParameters] MediaControllerServices services) =>
        {
            return Results.Ok(await services
                .RedisAdapter
                .GetOrCreateAsync($"trending:movies", () => services
                    .TmdbClient
                    .GetTrendingMoviesAsync(TimeWindow.Day), Duration1Hour));
        })
            .WithName("GetTrendingMovies")
            .WithSummary("Obtém os filmes em destaque")
            .WithDescription("Retorna os dados dos filmes em destaque no momento.")
            .Produces<SearchContainer<SearchMovie>>();

        group.MapGet("/trends/tv", async Task<IResult> ([AsParameters] MediaControllerServices services) =>
        {
            return Results.Ok(await services
                .RedisAdapter
                .GetOrCreateAsync($"trending:tv", () => services
                    .TmdbClient
                    .GetTrendingTvAsync(TimeWindow.Day), Duration1Hour));
        })
            .WithName("GetTrendingTVShows")
            .WithSummary("Obtém as séries de TV em destaque")
            .WithDescription("Retorna os dados das séries de TV em destaque no momento.")
            .Produces<SearchContainer<SearchTv>>();

        group.MapGet("/now/playing", async Task<IResult> ([AsParameters] MediaControllerServices services) =>
        {
            return Results.Ok(await services
                .RedisAdapter
                .GetOrCreateAsync($"now:playing", () => services
                    .TmdbClient
                    .GetMovieNowPlayingListAsync(), Duration1Hour));
        })
            .WithName("GetNowPlayingMovies")
            .WithSummary("Obtém os filmes em cartaz")
            .WithDescription("Retorna os dados dos filmes que estão em cartaz no momento.")
            .Produces<SearchContainerWithDates<SearchMovie>>();

        group.MapPut("/{mediaType}/{tmdbId:int}/rating", async Task<IResult> (DomainMediaType mediaType, int tmdbId, RateMediaRequest request, [AsParameters] MediaRatingServices services) =>
        {
            var userId = services.Claims.GetUserId();
            if (userId is null)
                return Results.Unauthorized();

            var result = await services.MessageBus.InvokeAsync<ErrorOr<MediaRatingResult>>(
                new RateMediaCommand(userId.Value, tmdbId, mediaType, request.Score, request.Comment));

            return result.IsError ? ToErrorResult(result.Errors) : Results.Ok(result.Value);
        })
            .WithName("RateMedia")
            .WithSummary("Avalia uma mídia com nota de 1 a 10")
            .WithDescription("Cria ou atualiza a avaliação do usuário autenticado para um filme ou série (nota de 1 a 10 e comentário opcional).")
            .AddEndpointFilter<ValidationFilter<RateMediaRequest>>()
            .Produces<MediaRatingResult>()
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .RequireAuthorization();

        group.MapDelete("/{mediaType}/{tmdbId:int}/rating", async Task<IResult> (DomainMediaType mediaType, int tmdbId, [AsParameters] MediaRatingServices services) =>
        {
            var userId = services.Claims.GetUserId();
            if (userId is null)
                return Results.Unauthorized();

            var result = await services.MessageBus.InvokeAsync<ErrorOr<Deleted>>(
                new DeleteMediaRatingCommand(userId.Value, tmdbId, mediaType));

            return result.IsError ? ToErrorResult(result.Errors) : Results.NoContent();
        })
            .WithName("DeleteMediaRating")
            .WithSummary("Remove a avaliação de uma mídia")
            .WithDescription("Remove a avaliação feita pelo usuário autenticado para a mídia informada.")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound)
            .RequireAuthorization();

        group.MapGet("/{mediaType}/{tmdbId:int}/ratings", async Task<IResult> (DomainMediaType mediaType, int tmdbId, [AsParameters] MediaRatingServices services) =>
        {
            var result = await services.MessageBus.InvokeAsync<ErrorOr<MediaRatingsSummaryResult>>(
                new GetMediaRatingsQuery(tmdbId, mediaType));

            return result.IsError ? ToErrorResult(result.Errors) : Results.Ok(result.Value);
        })
            .WithName("GetMediaRatings")
            .WithSummary("Obtém as avaliações de uma mídia")
            .WithDescription("Retorna a média das notas, o total de avaliações e a lista de avaliações da mídia informada.")
            .Produces<MediaRatingsSummaryResult>();

        group.MapGet("/ratings/me", async Task<IResult> ([AsParameters] MediaRatingServices services) =>
        {
            var userId = services.Claims.GetUserId();
            if (userId is null)
                return Results.Unauthorized();

            var result = await services.MessageBus.InvokeAsync<ErrorOr<IReadOnlyList<MediaRatingResult>>>(
                new GetMyMediaRatingsQuery(userId.Value));

            return result.IsError ? ToErrorResult(result.Errors) : Results.Ok(result.Value);
        })
            .WithName("GetMyMediaRatings")
            .WithSummary("Obtém as avaliações do usuário autenticado")
            .WithDescription("Retorna todas as avaliações de mídias feitas pelo usuário autenticado.")
            .Produces<IReadOnlyList<MediaRatingResult>>()
            .Produces(StatusCodes.Status401Unauthorized)
            .RequireAuthorization();
    }

    private static IResult ToErrorResult(List<Error> errors) => errors[0].Type switch
    {
        ErrorType.NotFound => Results.NotFound(errors),
        ErrorType.Forbidden => Results.Json(errors, statusCode: StatusCodes.Status403Forbidden),
        ErrorType.Conflict => Results.Conflict(errors),
        _ => Results.BadRequest(errors)
    };
}
