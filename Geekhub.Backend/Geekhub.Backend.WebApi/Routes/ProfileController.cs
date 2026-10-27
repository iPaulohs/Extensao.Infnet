using ErrorOr;
using Geekhub.Backend.Domain.Commands;
using Geekhub.Backend.Domain.Results;
using Geekhub.Backend.WebApi.Filters;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Geekhub.Backend.WebApi.Dto.Request.Commands;
using Geekhub.Backend.WebApi.Extensions;
using System.Security.Claims;

namespace Geekhub.Backend.WebApi.Routes;

public static class ProfileController
{
    private record ProfileControllerServices(
        [FromServices] IMessageBus MessageBus,
        ClaimsPrincipal Claims
    );

    public static void MapProfileController(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/accounts")
            .WithTags("Profile")
            .WithDescription("Opera??es relacionadas ao perfil do usu?rio.");

        group.MapPatch("/profile/pic", async Task<IResult> (Guid id, [AsParameters] ProfileControllerServices Services) =>
        {
            throw new NotImplementedException();
        })
            .WithName("UpdateProfilePicture")
            .WithSummary("Atualiza a foto de perfil")
            .WithDescription("Atualiza a foto de perfil da conta de usuário correspondente ao identificador informado.")
            .RequireAuthorization();

        group.MapGet("/profile/pic", async Task<IResult> (Guid id, [AsParameters] ProfileControllerServices Services) =>
        {
            throw new NotImplementedException();
        })
            .WithName("GetProfilePicture")
            .WithSummary("Obtém a foto de perfil")
            .WithDescription("Retorna a foto de perfil da conta de usuário correspondente ao identificador informado.")
            .RequireAuthorization();

        group.MapDelete("/profile/pic", async Task<IResult> (Guid id, [AsParameters] ProfileControllerServices Services) =>
        {
            throw new NotImplementedException();
        })
            .WithName("DeleteProfilePicture")
            .WithSummary("Remove a foto de perfil")
            .WithDescription("Remove a foto de perfil da conta de usuário correspondente ao identificador informado.")
            .RequireAuthorization();

        group.MapPatch("/profile/email", async Task<IResult> (Guid id, string newEmail, [AsParameters] ProfileControllerServices Services) =>
        {
            throw new NotImplementedException();
        })
            .WithName("UpdateAccountEmail")
            .WithSummary("Atualiza o email da conta")
            .WithDescription("Altera o endereço de email associado à conta de usuário.")
            .RequireAuthorization();

        group.MapPatch("/profile/username", async Task<IResult> (Guid id, string newUsername, [AsParameters] ProfileControllerServices Services) =>
        {
            throw new NotImplementedException();
        })
            .WithName("UpdateAccountUsername")
            .WithSummary("Atualiza o nome de usuário")
            .WithDescription("Altera o nome de usuário associado à conta.")
            .RequireAuthorization();

        group.MapPost("/profile/email/verify", async Task<IResult> (VerifyEmailRequest request, [AsParameters] ProfileControllerServices Services) =>
        {
            var userId = Services.Claims.GetUserId();
            if (userId is null)
                return Results.Unauthorized();

            var result = await Services.MessageBus.InvokeAsync<ErrorOr<Success>>(
                new VerifyEmailCommand(userId.Value, request.Code));

            if (result.IsError)
                return result.FirstError.Type == ErrorType.NotFound
                    ? Results.NotFound(result.Errors)
                    : Results.BadRequest(result.Errors);

            return Results.NoContent();
        })
            .WithName("VerifyEmail")
            .WithSummary("Verifica o endereço de email")
            .WithDescription("Recebe o JWT no cabeçalho Authorization: Bearer e o código de 6 dígitos no corpo JSON. Marca o email da conta autenticada como verificado.")
            .AddEndpointFilter<ValidationFilter<VerifyEmailRequest>>()
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound)
            .RequireAuthorization();
    }
}
