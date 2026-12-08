using ErrorOr;
using Geekhub.Backend.Domain.Commands;
using Geekhub.Backend.Domain.Results;
using Geekhub.Backend.WebApi.Extensions;
using Geekhub.Backend.WebApi.Filters;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Wolverine;

namespace Geekhub.Backend.WebApi.Routes;

public static class AuthenticationController
{
    private record AuthenticationControllerServices(
        [FromServices] IMessageBus MessageBus,
        ClaimsPrincipal Claims
    );

    public static void MapAuthenticationController(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/accounts")
            .WithTags("Authentication")
            .WithDescription("Operações relacionadas à autenticação, tokens e senhas.");

        group.MapPost("/login", async Task<IResult> (LoginCommand command, [AsParameters] AuthenticationControllerServices Services) =>
        {
            var result = await Services
                .MessageBus
                .InvokeAsync<ErrorOr<AccountDataResult>>(command);

            if (result.IsError)
            {
                return Results.BadRequest(result.Errors);
            }

            return Results.Ok(result.Value);
        })
            .WithName("Login")
            .WithSummary("Realiza o login")
            .WithDescription("Autentica um usuário utilizando suas credenciais e inicia uma sessão autenticada.")
            .AddEndpointFilter<ValidationFilter<LoginCommand>>()
            .Produces<ErrorOr<AccountDataResult>>()
            .RequireRateLimiting("auth")
            .AllowAnonymous();

        group.MapPatch("/profile/password", async Task<IResult> (UpdatePasswordRequest request, [AsParameters] AuthenticationControllerServices Services) =>
        {
            var userId = Services.Claims.GetUserId();
            if (userId is null)
                return Results.Unauthorized();

            var result = await Services.MessageBus.InvokeAsync<ErrorOr<Updated>>(
                new UpdatePasswordCommand(userId.Value, request.CurrentPassword, request.NewPassword));

            return result.IsError ? ToErrorResult(result.Errors) : Results.NoContent();
        })
            .WithName("UpdateAccountPassword")
            .WithSummary("Atualiza a senha da conta")
            .WithDescription("Altera a senha da conta autenticada. Recebe o JWT no cabeçalho Authorization: Bearer e a senha atual e a nova senha no corpo JSON.")
            .AddEndpointFilter<ValidationFilter<UpdatePasswordRequest>>()
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound)
            .RequireAuthorization();

        group.MapPost("/token/refresh", async Task<IResult> ([AsParameters] AuthenticationControllerServices Services) =>
        {
            var userId = Services.Claims.GetUserId();
            if (userId is null)
                return Results.Unauthorized();

            var result = await Services.MessageBus.InvokeAsync<ErrorOr<AccountDataResult>>(
                new RefreshTokenCommand(userId.Value));

            return result.IsError ? ToErrorResult(result.Errors) : Results.Ok(result.Value);
        })
            .WithName("RefreshToken")
            .WithSummary("Atualiza o token de acesso")
            .WithDescription("Gera um novo token de acesso a partir do JWT ainda válido enviado no cabeçalho Authorization: Bearer.")
            .Produces<AccountDataResult>()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound)
            .RequireAuthorization();

        group.MapPost("/profile/password/forgot", async Task<IResult> (ForgotPasswordCommand command, [AsParameters] AuthenticationControllerServices Services) =>
        {
            var result = await Services.MessageBus.InvokeAsync<ErrorOr<Success>>(command);

            return result.IsError ? ToErrorResult(result.Errors) : Results.Accepted();
        })
            .WithName("ForgotPassword")
            .WithSummary("Solicita recuperação de senha")
            .WithDescription("Envia um código de recuperação de 6 dígitos para o email informado, caso exista uma conta associada. A resposta é sempre a mesma, exista a conta ou não.")
            .AddEndpointFilter<ValidationFilter<ForgotPasswordCommand>>()
            .Produces(StatusCodes.Status202Accepted)
            .Produces(StatusCodes.Status400BadRequest)
            .RequireRateLimiting("auth")
            .AllowAnonymous();

        group.MapPost("/profile/password/reset", async Task<IResult> (ResetPasswordCommand command, [AsParameters] AuthenticationControllerServices Services) =>
        {
            var result = await Services.MessageBus.InvokeAsync<ErrorOr<Updated>>(command);

            return result.IsError ? ToErrorResult(result.Errors) : Results.NoContent();
        })
            .WithName("ResetPassword")
            .WithSummary("Redefine a senha")
            .WithDescription("Redefine a senha da conta utilizando o email, o código de recuperação recebido por email e a nova senha.")
            .AddEndpointFilter<ValidationFilter<ResetPasswordCommand>>()
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status400BadRequest)
            .RequireRateLimiting("auth")
            .AllowAnonymous();
    }

    private static IResult ToErrorResult(List<Error> errors) => errors[0].Type switch
    {
        ErrorType.NotFound => Results.NotFound(errors),
        ErrorType.Unauthorized => Results.Unauthorized(),
        _ => Results.BadRequest(errors)
    };
}
