using ErrorOr;
using Geekhub.Backend.Domain.Commands;
using Geekhub.Backend.Domain.Results;
using Geekhub.Backend.WebApi.Filters;
using Microsoft.AspNetCore.Mvc;
using Wolverine;

namespace Geekhub.Backend.WebApi.Routes;

public static class AuthenticationController
{
    private record AuthenticationControllerServices(
        [FromServices] IMessageBus MessageBus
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
            .AllowAnonymous();

        group.MapPatch("/profile/password", async Task<IResult> (Guid id, [AsParameters] AuthenticationControllerServices Services) =>
        {
            throw new NotImplementedException();
        })
            .WithName("UpdateAccountPassword")
            .WithSummary("Atualiza a senha da conta")
            .WithDescription("Altera a senha utilizada para autenticação na conta de usuário.")
            .RequireAuthorization();

        group.MapPost("/token/refresh", async Task<IResult> ([AsParameters] AuthenticationControllerServices Services) =>
        {
            throw new NotImplementedException();
        })
            .WithName("RefreshToken")
            .WithSummary("Atualiza o token de acesso")
            .WithDescription("Gera um novo token de acesso utilizando um token de atualização válido.")
            .RequireAuthorization();

        group.MapPost("/profile/password/forgot", async Task<IResult> ([AsParameters] AuthenticationControllerServices Services) =>
        {
            throw new NotImplementedException();
        })
            .WithName("ForgotPassword")
            .WithSummary("Solicita recuperação de senha")
            .WithDescription("Inicia o processo de recuperação de senha para a conta associada às informações fornecidas.")
            .RequireAuthorization();

        group.MapPost("/profile/password/reset", async Task<IResult> ([AsParameters] AuthenticationControllerServices Services) =>
        {
            throw new NotImplementedException();
        })
            .WithName("ResetPassword")
            .WithSummary("Redefine a senha")
            .WithDescription("Redefine a senha da conta utilizando as informações de recuperação fornecidas.")
            .RequireAuthorization();
    }
}
