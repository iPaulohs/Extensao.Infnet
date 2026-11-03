using ErrorOr;
using Geekhub.Backend.Domain.Commands;
using Geekhub.Backend.Domain.Queries;
using Geekhub.Backend.Domain.Results;
using Geekhub.Backend.WebApi.Filters;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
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
            .WithDescription("Operações relacionadas ao perfil do usuário.");

        group.MapPatch("/profile/pic", async Task<IResult> (IFormFile file, [AsParameters] ProfileControllerServices Services) =>
        {
            var userId = Services.Claims.GetUserId();
            if (userId is null)
                return Results.Unauthorized();

            await using var content = file.OpenReadStream();

            var result = await Services.MessageBus.InvokeAsync<ErrorOr<Updated>>(
                new UpdateProfilePictureCommand(userId.Value, content, file.Length));

            return result.IsError ? ToErrorResult(result.Errors) : Results.NoContent();
        })
            .WithName("UpdateProfilePicture")
            .WithSummary("Atualiza a foto de perfil")
            .WithDescription("Recebe a imagem no campo \"file\" de um formulário multipart/form-data e substitui a foto de perfil da conta autenticada. Aceita JPEG, PNG ou WebP de até 5 MB.")
            .Accepts<IFormFile>("multipart/form-data")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound)
            .DisableAntiforgery()
            .RequireAuthorization();

        group.MapGet("/profile/pic", async Task<IResult> ([AsParameters] ProfileControllerServices Services) =>
        {
            var userId = Services.Claims.GetUserId();
            if (userId is null)
                return Results.Unauthorized();

            var result = await Services.MessageBus.InvokeAsync<ErrorOr<ProfilePictureResult>>(
                new GetProfilePictureQuery(userId.Value));

            return result.IsError ? ToErrorResult(result.Errors) : Results.Ok(result.Value);
        })
            .WithName("GetProfilePicture")
            .WithSummary("Obtém a foto de perfil")
            .WithDescription("Retorna uma URL temporária (válida por 1 hora) para baixar a foto de perfil da conta autenticada.")
            .Produces<ProfilePictureResult>()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound)
            .RequireAuthorization();

        group.MapDelete("/profile/pic", async Task<IResult> ([AsParameters] ProfileControllerServices Services) =>
        {
            var userId = Services.Claims.GetUserId();
            if (userId is null)
                return Results.Unauthorized();

            var result = await Services.MessageBus.InvokeAsync<ErrorOr<Deleted>>(
                new DeleteProfilePictureCommand(userId.Value));

            return result.IsError ? ToErrorResult(result.Errors) : Results.NoContent();
        })
            .WithName("DeleteProfilePicture")
            .WithSummary("Remove a foto de perfil")
            .WithDescription("Remove a foto de perfil da conta autenticada.")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound)
            .RequireAuthorization();

        group.MapPatch("/profile/email", async Task<IResult> (UpdateEmailRequest request, [AsParameters] ProfileControllerServices Services) =>
        {
            var userId = Services.Claims.GetUserId();
            if (userId is null)
                return Results.Unauthorized();

            var result = await Services.MessageBus.InvokeAsync<ErrorOr<Updated>>(
                new UpdateEmailCommand(userId.Value, request.NewEmail, request.CurrentPassword));

            return result.IsError ? ToErrorResult(result.Errors) : Results.NoContent();
        })
            .WithName("UpdateAccountEmail")
            .WithSummary("Atualiza o email da conta")
            .WithDescription("Altera o email da conta autenticada mediante a senha atual. O novo email fica não verificado e recebe um código de verificação, que deve ser confirmado pela rota de verificação de email.")
            .AddEndpointFilter<ValidationFilter<UpdateEmailRequest>>()
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound)
            .RequireAuthorization();

        group.MapPatch("/profile/username", async Task<IResult> (UpdateUsernameRequest request, [AsParameters] ProfileControllerServices Services) =>
        {
            var userId = Services.Claims.GetUserId();
            if (userId is null)
                return Results.Unauthorized();

            var result = await Services.MessageBus.InvokeAsync<ErrorOr<Updated>>(
                new UpdateUsernameCommand(userId.Value, request.NewUsername));

            return result.IsError ? ToErrorResult(result.Errors) : Results.NoContent();
        })
            .WithName("UpdateAccountUsername")
            .WithSummary("Atualiza o nome de usuário")
            .WithDescription("Altera o nome de usuário da conta autenticada, desde que não esteja em uso por outra conta.")
            .AddEndpointFilter<ValidationFilter<UpdateUsernameRequest>>()
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound)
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

    private static IResult ToErrorResult(List<Error> errors) => errors[0].Type switch
    {
        ErrorType.NotFound => Results.NotFound(errors),
        _ => Results.BadRequest(errors)
    };
}
