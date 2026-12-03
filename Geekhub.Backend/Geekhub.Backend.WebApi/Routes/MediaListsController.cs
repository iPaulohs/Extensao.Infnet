using ErrorOr;
using Geekhub.Backend.Domain.Commands;
using Geekhub.Backend.Domain.Models;
using Geekhub.Backend.Domain.Queries;
using Geekhub.Backend.Domain.Results;
using Geekhub.Backend.WebApi.Extensions;
using Geekhub.Backend.WebApi.Filters;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Wolverine;

namespace Geekhub.Backend.WebApi.Routes;

public static class MediaListsController
{
    private record MediaListsControllerServices(
        [FromServices] IMessageBus MessageBus,
        ClaimsPrincipal Claims
    );

    public static void MapMediaListsController(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/media/lists")
            .WithTags("MediaLists")
            .WithDescription("Operações para criação e gerenciamento de listas personalizadas de mídias (já viu, quer ver, etc.) e convidados.")
            .RequireAuthorization();

        group.MapPost("/", async Task<IResult> (CreateMediaListRequest request, [AsParameters] MediaListsControllerServices services) =>
        {
            var userId = services.Claims.GetUserId();
            if (userId is null)
                return Results.Unauthorized();

            var result = await services.MessageBus.InvokeAsync<ErrorOr<MediaListDetailResult>>(
                new CreateMediaListCommand(userId.Value, request.Title, request.Description, request.Type));

            return result.IsError ? ToErrorResult(result.Errors) : Results.Created($"/media/lists/{result.Value.Id}", result.Value);
        })
            .WithName("CreateMediaList")
            .WithSummary("Cria uma nova lista de mídias")
            .WithDescription("Cria uma lista com título, descrição opcional e tipo (Custom, Watched, WantToWatch, Watching).")
            .AddEndpointFilter<ValidationFilter<CreateMediaListRequest>>()
            .Produces<MediaListDetailResult>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized);

        group.MapGet("/", async Task<IResult> ([AsParameters] MediaListsControllerServices services) =>
        {
            var userId = services.Claims.GetUserId();
            if (userId is null)
                return Results.Unauthorized();

            var result = await services.MessageBus.InvokeAsync<ErrorOr<IReadOnlyList<MediaListSummaryResult>>>(
                new GetMyMediaListsQuery(userId.Value));

            return result.IsError ? ToErrorResult(result.Errors) : Results.Ok(result.Value);
        })
            .WithName("GetMyMediaLists")
            .WithSummary("Obtém as listas do usuário")
            .WithDescription("Retorna todas as listas criadas pelo usuário autenticado ou em que ele foi adicionado como convidado.")
            .Produces<IReadOnlyList<MediaListSummaryResult>>()
            .Produces(StatusCodes.Status401Unauthorized);

        group.MapGet("/{listId:guid}", async Task<IResult> (Guid listId, [AsParameters] MediaListsControllerServices services) =>
        {
            var userId = services.Claims.GetUserId();
            if (userId is null)
                return Results.Unauthorized();

            var result = await services.MessageBus.InvokeAsync<ErrorOr<MediaListDetailResult>>(
                new GetMediaListByIdQuery(listId, userId.Value));

            return result.IsError ? ToErrorResult(result.Errors) : Results.Ok(result.Value);
        })
            .WithName("GetMediaListById")
            .WithSummary("Obtém os detalhes de uma lista")
            .WithDescription("Retorna os dados da lista, seus itens e seus convidados. Acessível ao criador e aos convidados.")
            .Produces<MediaListDetailResult>()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

        group.MapPut("/{listId:guid}", async Task<IResult> (Guid listId, UpdateMediaListRequest request, [AsParameters] MediaListsControllerServices services) =>
        {
            var userId = services.Claims.GetUserId();
            if (userId is null)
                return Results.Unauthorized();

            var result = await services.MessageBus.InvokeAsync<ErrorOr<MediaListDetailResult>>(
                new UpdateMediaListCommand(listId, userId.Value, request.Title, request.Description, request.Type));

            return result.IsError ? ToErrorResult(result.Errors) : Results.Ok(result.Value);
        })
            .WithName("UpdateMediaList")
            .WithSummary("Atualiza uma lista de mídias")
            .WithDescription("Atualiza título, descrição e tipo da lista. Apenas o criador pode editar.")
            .AddEndpointFilter<ValidationFilter<UpdateMediaListRequest>>()
            .Produces<MediaListDetailResult>()
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

        group.MapDelete("/{listId:guid}", async Task<IResult> (Guid listId, [AsParameters] MediaListsControllerServices services) =>
        {
            var userId = services.Claims.GetUserId();
            if (userId is null)
                return Results.Unauthorized();

            var result = await services.MessageBus.InvokeAsync<ErrorOr<Deleted>>(
                new DeleteMediaListCommand(listId, userId.Value));

            return result.IsError ? ToErrorResult(result.Errors) : Results.NoContent();
        })
            .WithName("DeleteMediaList")
            .WithSummary("Exclui uma lista de mídias")
            .WithDescription("Remove permanentemente uma lista. Apenas o criador pode excluir.")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

        group.MapPost("/{listId:guid}/items", async Task<IResult> (Guid listId, AddMediaListItemRequest request, [AsParameters] MediaListsControllerServices services) =>
        {
            var userId = services.Claims.GetUserId();
            if (userId is null)
                return Results.Unauthorized();

            var result = await services.MessageBus.InvokeAsync<ErrorOr<MediaListItemResult>>(
                new AddMediaListItemCommand(listId, userId.Value, request.TmdbId, request.MediaType));

            return result.IsError ? ToErrorResult(result.Errors) : Results.Created($"/media/lists/{listId}", result.Value);
        })
            .WithName("AddMediaListItem")
            .WithSummary("Adiciona uma mídia à lista")
            .WithDescription("Adiciona um filme ou série (TmdbId e MediaType) à lista. Acessível ao criador e aos convidados.")
            .AddEndpointFilter<ValidationFilter<AddMediaListItemRequest>>()
            .Produces<MediaListItemResult>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

        group.MapDelete("/{listId:guid}/items/{mediaType}/{tmdbId:int}", async Task<IResult> (Guid listId, MediaType mediaType, int tmdbId, [AsParameters] MediaListsControllerServices services) =>
        {
            var userId = services.Claims.GetUserId();
            if (userId is null)
                return Results.Unauthorized();

            var result = await services.MessageBus.InvokeAsync<ErrorOr<Deleted>>(
                new RemoveMediaListItemCommand(listId, userId.Value, tmdbId, mediaType));

            return result.IsError ? ToErrorResult(result.Errors) : Results.NoContent();
        })
            .WithName("RemoveMediaListItem")
            .WithSummary("Remove uma mídia da lista")
            .WithDescription("Remove um filme ou série da lista. Acessível ao criador e aos convidados.")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

        group.MapPost("/{listId:guid}/guests/{guestUserId:guid}", async Task<IResult> (Guid listId, Guid guestUserId, [AsParameters] MediaListsControllerServices services) =>
        {
            var userId = services.Claims.GetUserId();
            if (userId is null)
                return Results.Unauthorized();

            var result = await services.MessageBus.InvokeAsync<ErrorOr<SocialUserResult>>(
                new AddMediaListGuestCommand(listId, userId.Value, guestUserId));

            return result.IsError ? ToErrorResult(result.Errors) : Results.Ok(result.Value);
        })
            .WithName("AddMediaListGuest")
            .WithSummary("Adiciona um amigo como convidado da lista")
            .WithDescription("Convida um amigo mútuo (verificado no Neo4j) para colaborar na lista. Apenas o criador pode convidar.")
            .Produces<SocialUserResult>()
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

        group.MapDelete("/{listId:guid}/guests/{guestUserId:guid}", async Task<IResult> (Guid listId, Guid guestUserId, [AsParameters] MediaListsControllerServices services) =>
        {
            var userId = services.Claims.GetUserId();
            if (userId is null)
                return Results.Unauthorized();

            var result = await services.MessageBus.InvokeAsync<ErrorOr<Deleted>>(
                new RemoveMediaListGuestCommand(listId, userId.Value, guestUserId));

            return result.IsError ? ToErrorResult(result.Errors) : Results.NoContent();
        })
            .WithName("RemoveMediaListGuest")
            .WithSummary("Remove um convidado da lista")
            .WithDescription("Remove o acesso de um convidado à lista. Apenas o criador pode remover convidados.")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);
    }

    private static IResult ToErrorResult(List<Error> errors) => errors[0].Type switch
    {
        ErrorType.NotFound => Results.NotFound(errors),
        ErrorType.Forbidden => Results.Json(errors, statusCode: StatusCodes.Status403Forbidden),
        ErrorType.Conflict => Results.Conflict(errors),
        _ => Results.BadRequest(errors)
    };
}
