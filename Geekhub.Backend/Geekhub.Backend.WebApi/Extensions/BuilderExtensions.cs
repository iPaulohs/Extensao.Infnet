using Geekhub.Backend.WebApi.Routes;
using Scalar.AspNetCore;
using Serilog;

namespace Geekhub.Backend.WebApi.Extensions
{
    public static class BuilderExtensions
    {
        public static void AddBuilderExtensions(this WebApplication app)
        {
            app.UseExceptionHandler();
            app.UseSerilogRequestLogging();
            app.UseCors();
            app.UseRateLimiter();
            app.MapOpenApi();
            app.MapScalarApiReference();
            app.MapHealthChecks("/health");
            app.MapAccountsController();
            app.MapAuthenticationController();
            app.MapProfileController();
            app.MapMediaController();
            app.MapMediaListsController();
            app.MapSocialController();
            app.UseAuthentication();
            app.UseAuthorization();
        }
    }
}
