using Geekhub.Backend.WebApi.Extensions;
using Serilog;
using Serilog.Formatting.Json;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSerilog((services, configuration) => configuration
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .WriteTo.Console(new JsonFormatter(renderMessage: true)));

builder.AddHostExtensions();

builder.Services.AddExtensionsServices(builder.Configuration);

var app = builder.Build();

app.AddBuilderExtensions();

app.Run();
