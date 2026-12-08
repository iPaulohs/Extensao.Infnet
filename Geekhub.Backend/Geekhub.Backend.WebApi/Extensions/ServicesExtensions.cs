using FluentValidation;
using Geekhub.Backend.Application;
using Geekhub.Backend.Domain;
using Geekhub.Backend.Domain.Adapters;
using Geekhub.Backend.Domain.Models;
using Geekhub.Backend.Infrastructure.DatabaseAdapter;
using Geekhub.Backend.Infrastructure.RedisAdapter.Microsoft.Extensions.DependencyInjection;
using Mapster;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Threading.RateLimiting;

namespace Geekhub.Backend.WebApi.Extensions;

public static class ServicesExtensions
{
    public static void AddExtensionsServices(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddOpenApi()
            .AddValidatorsFromAssemblyContaining<DomainAssemblyReference>()
            .AddMapster();

        TypeAdapterConfig
            .GlobalSettings
            .Scan(typeof(ApplicationAssemblyReference).Assembly);

        services
            .AddMinIoAdapter(config =>
            {
                config.Endpoint = configuration
                    .GetSection("MinIoAdapterOptions:Endpoint").Value!;
                config.AccessKey = configuration
                    .GetSection("MinIoAdapterOptions:AccessKey").Value!;
                config.SecretKey = configuration
                    .GetSection("MinIoAdapterOptions:SecretKey").Value!;
            })
            .AddDatabaseAdapter(config =>
            {
                config.ConnectionString = configuration
                    .GetSection("DatabaseAdapterOptions:ConnectionString").Value!;
            })
            .AddTmdbAdapter(config =>
            {
                config.ApiKey = configuration
                    .GetSection("TmdbAdapterOptions:ApiKey").Value!;
            })
            .AddRedisAdapter(config =>
            {
                config.Configuration = configuration
                    .GetSection("RedisAdapterOptions:Configuration").Value!;
            })
            .AddNeo4JAdapter(config =>
            {
                configuration.GetSection(Neo4JAdapterOptions.SectionName).Bind(config);
            })
            .AddApplication();

        services.AddAuthentication(opt =>
        {
            opt.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            opt.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = configuration["Jwt:Issuer"],
                    ValidAudience = configuration["Jwt:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:Key"]!)),
                    ClockSkew = TimeSpan.Zero
                };

                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var userId = context.Principal?.GetUserId();
                        if (userId is null)
                        {
                            context.Fail("Token sem identificador de usuário.");
                            return;
                        }

                        var cache = context.HttpContext.RequestServices.GetRequiredService<IRedisAdapter>();
                        var dbContext = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();

                        var isActive = await cache.GetOrCreateAsync<bool?>(
                            $"user:active:{userId.Value:N}",
                            async () =>
                            {
                                var exists = await dbContext.Users.AnyAsync(
                                    x => x.Id == userId.Value, context.HttpContext.RequestAborted);
                                return exists ? true : null;
                            },
                            TimeSpan.FromMinutes(5),
                            context.HttpContext.RequestAborted);

                        if (isActive is not true)
                            context.Fail("Conta inexistente ou excluída.");
                    }
                };
            });

        services.AddAuthorization();

        services.AddProblemDetails();

        services.AddHealthChecks();

        services.AddCors(options =>
        {
            options.AddDefaultPolicy(policy =>
                policy.AllowAnyOrigin()
                    .AllowAnyMethod()
                    .AllowAnyHeader());
        });

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddFixedWindowLimiter("auth", limiter =>
            {
                limiter.PermitLimit = 30;
                limiter.Window = TimeSpan.FromMinutes(1);
                limiter.QueueLimit = 0;
            });
        });

        services.Configure<JwtSettings>(
            configuration.GetSection(JwtSettings.SectionName));
    }
}
