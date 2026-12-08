using ErrorOr;
using Geekhub.Backend.WebApi.Dto.Request.Commands;
using Geekhub.Backend.Domain.Commands;
using Geekhub.Backend.Domain.Queries;
using Geekhub.Backend.Domain.Results;
using Geekhub.Backend.WebApi.Extensions;
using Geekhub.Backend.WebApi.Filters;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Wolverine;

namespace Geekhub.Backend.WebApi.Routes;

public static class AccountsController
{
    private record AccountsControllerServices(
        [FromServices] IMessageBus MessageBus,
        ClaimsPrincipal Claims
    );

    public static void MapAccountsController(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/accounts")
            .WithTags("Accounts")
            .WithDescription("Opera??es relacionadas ?s contas de usu?rio.");

        group.MapPost("/create", async Task<IResult> (CreateAccountCommand request, [AsParameters] AccountsControllerServices Services) =>
        {
            var result = await Services
                .MessageBus
                .InvokeAsync<ErrorOr<AccountInfoResult>>(request);

            if (result.IsError)
            {
                return Results.BadRequest(result.Errors);
            }

            return Results.Ok(result.Value);
        })
            .WithName("CreateAccount")
            .WithSummary("Cria uma nova conta")
            .WithDescription("Realiza a criação de uma nova conta de usuário no sistema. O token de acesso deve ser obtido pela rota de login.")
            .AddEndpointFilter<ValidationFilter<CreateAccountCommand>>()
            .Produces<ErrorOr<AccountInfoResult>>();

        group.MapGet("/id", async Task<IResult> ([AsParameters] AccountsControllerServices Services) =>
        {
            var userId = Services.Claims.GetUserId();
            if (userId is null)
                return Results.Unauthorized();

            var result = await Services.MessageBus.InvokeAsync<ErrorOr<AccountInfoResult>>(
                new GetAccountByIdQuery(userId.Value));

            return result.IsError ? ToErrorResult(result.Errors) : Results.Ok(result.Value);
        })
            .WithName("GetAccountById")
            .WithSummary("Obtém a conta autenticada")
            .WithDescription("Retorna os dados da conta do usuário identificado pelo JWT enviado no cabeçalho Authorization: Bearer.")
            .Produces<AccountInfoResult>()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound)
            .RequireAuthorization();

        group.MapGet("/username", async Task<IResult> (string username, [AsParameters] AccountsControllerServices Services) =>
        {
            var userId = Services.Claims.GetUserId();
            if (userId is null)
                return Results.Unauthorized();

            var result = await Services.MessageBus.InvokeAsync<ErrorOr<AccountInfoResult>>(
                new GetAccountByUsernameQuery(userId.Value, username));

            return result.IsError ? ToErrorResult(result.Errors) : Results.Ok(result.Value);
        })
            .WithName("GetAccountByUsername")
            .WithSummary("Obtém uma conta pelo nome de usuário")
            .WithDescription("Retorna os dados da conta correspondente ao nome de usuário informado, desde que pertença ao usuário autenticado.")
            .Produces<AccountInfoResult>()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .RequireAuthorization();

        group.MapGet("/email", async Task<IResult> (string email, [AsParameters] AccountsControllerServices Services) =>
        {
            var userId = Services.Claims.GetUserId();
            if (userId is null)
                return Results.Unauthorized();

            var result = await Services.MessageBus.InvokeAsync<ErrorOr<AccountInfoResult>>(
                new GetAccountByEmailQuery(userId.Value, email));

            return result.IsError ? ToErrorResult(result.Errors) : Results.Ok(result.Value);
        })
            .WithName("GetAccountByEmail")
            .WithSummary("Obtém uma conta pelo email")
            .WithDescription("Retorna os dados da conta associada ao email informado, desde que pertença ao usuário autenticado.")
            .Produces<AccountInfoResult>()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .RequireAuthorization();

        group.MapDelete("/", async Task<IResult> ([AsParameters] AccountsControllerServices Services) =>
        {
            var userId = Services.Claims.GetUserId();
            if (userId is null)
                return Results.Unauthorized();

            var result = await Services.MessageBus.InvokeAsync<ErrorOr<Deleted>>(
                new DeleteAccountCommand(userId.Value));

            return result.IsError ? ToErrorResult(result.Errors) : Results.NoContent();
        })
            .WithName("DeleteAccount")
            .WithSummary("Exclui a conta autenticada")
            .WithDescription("Desativa (soft delete) a conta do usuário identificado pelo JWT enviado no cabeçalho Authorization: Bearer.")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound)
            .RequireAuthorization();

        group.MapGet("/search", async Task<IResult> (string term, int? limit, [AsParameters] AccountsControllerServices Services) =>
        {
            var result = await Services.MessageBus.InvokeAsync<ErrorOr<IReadOnlyList<SocialUserResult>>>(
                new SearchAccountsQuery(term, limit ?? 10));

            return result.IsError ? ToErrorResult(result.Errors) : Results.Ok(result.Value);
        })
            .WithName("SearchAccounts")
            .WithSummary("Busca usuários por nome ou username")
            .WithDescription("Retorna uma lista de perfis públicos compatíveis com o termo informado (sem expor email).")
            .Produces<IReadOnlyList<SocialUserResult>>()
            .Produces(StatusCodes.Status401Unauthorized)
            .RequireAuthorization();
    }

    private static IResult ToErrorResult(List<Error> errors) => errors[0].Type switch
    {
        ErrorType.NotFound => Results.NotFound(errors),
        ErrorType.Forbidden => Results.Json(errors, statusCode: StatusCodes.Status403Forbidden),
        _ => Results.BadRequest(errors)
    };
}
