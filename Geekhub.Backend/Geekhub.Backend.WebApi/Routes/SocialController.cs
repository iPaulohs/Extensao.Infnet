using ErrorOr;
using Geekhub.Backend.Domain.Commands;
using Geekhub.Backend.Domain.Queries;
using Geekhub.Backend.Domain.Results;
using Geekhub.Backend.WebApi.Extensions;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Wolverine;

namespace Geekhub.Backend.WebApi.Routes;

public static class SocialController
{
    private record SocialControllerServices(
        [FromServices] IMessageBus MessageBus,
        ClaimsPrincipal Claims
    );

    public static void MapSocialController(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/social")
            .WithTags("Social")
            .WithDescription("Operações relacionadas a amizades e seguidores entre contas.")
            .RequireAuthorization();

        group.MapPost("/follow/{targetUserId:guid}", async Task<IResult> (Guid targetUserId, [AsParameters] SocialControllerServices services) =>
        {
            var userId = services.Claims.GetUserId();
            if (userId is null)
                return Results.Unauthorized();

            var result = await services.MessageBus.InvokeAsync<ErrorOr<FollowResult>>(
                new FollowUserCommand(userId.Value, targetUserId));

            return result.IsError ? ToErrorResult(result.Errors) : Results.Ok(result.Value);
        })
            .WithName("FollowUser")
            .WithSummary("Segue outro usuário")
            .WithDescription("Cria um relacionamento de seguidor do usuário autenticado para o usuário alvo no Neo4j. Caso o usuário alvo já siga de volta, indica amizade mútua.")
            .Produces<FollowResult>()
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

        group.MapDelete("/follow/{targetUserId:guid}", async Task<IResult> (Guid targetUserId, [AsParameters] SocialControllerServices services) =>
        {
            var userId = services.Claims.GetUserId();
            if (userId is null)
                return Results.Unauthorized();

            var result = await services.MessageBus.InvokeAsync<ErrorOr<Deleted>>(
                new UnfollowUserCommand(userId.Value, targetUserId));

            return result.IsError ? ToErrorResult(result.Errors) : Results.NoContent();
        })
            .WithName("UnfollowUser")
            .WithSummary("Deixa de seguir outro usuário")
            .WithDescription("Remove o relacionamento de seguidor do usuário autenticado para o usuário alvo no Neo4j.")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound);

        group.MapGet("/{userId:guid}/friends", async Task<IResult> (Guid userId, [AsParameters] SocialControllerServices services) =>
        {
            var result = await services.MessageBus.InvokeAsync<ErrorOr<IReadOnlyList<SocialUserResult>>>(
                new GetUserFriendsQuery(userId));

            return result.IsError ? ToErrorResult(result.Errors) : Results.Ok(result.Value);
        })
            .WithName("GetUserFriends")
            .WithSummary("Obtém as amizades mútuas de um usuário")
            .WithDescription("Retorna a lista de usuários que possuem relacionamento mútuo (seguem-se de volta) com o usuário informado.")
            .Produces<IReadOnlyList<SocialUserResult>>()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound);

        group.MapGet("/{userId:guid}/followers", async Task<IResult> (Guid userId, [AsParameters] SocialControllerServices services) =>
        {
            var result = await services.MessageBus.InvokeAsync<ErrorOr<IReadOnlyList<SocialUserResult>>>(
                new GetUserFollowersQuery(userId));

            return result.IsError ? ToErrorResult(result.Errors) : Results.Ok(result.Value);
        })
            .WithName("GetUserFollowers")
            .WithSummary("Obtém os seguidores de um usuário")
            .WithDescription("Retorna a lista de usuários que seguem o usuário informado.")
            .Produces<IReadOnlyList<SocialUserResult>>()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound);

        group.MapGet("/{userId:guid}/following", async Task<IResult> (Guid userId, [AsParameters] SocialControllerServices services) =>
        {
            var result = await services.MessageBus.InvokeAsync<ErrorOr<IReadOnlyList<SocialUserResult>>>(
                new GetUserFollowingQuery(userId));

            return result.IsError ? ToErrorResult(result.Errors) : Results.Ok(result.Value);
        })
            .WithName("GetUserFollowing")
            .WithSummary("Obtém quem o usuário está seguindo")
            .WithDescription("Retorna a lista de usuários seguidos pelo usuário informado.")
            .Produces<IReadOnlyList<SocialUserResult>>()
            .Produces(StatusCodes.Status401Unauthorized)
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
