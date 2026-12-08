using Confluent.Kafka;
using Geekhub.EventHandler.Infrastructure.EmailAdapter.Microsoft.Extensions.DependencyInjection;
using Geekhub.EventHandler.Infrastructure.Neo4JAdapter.Microsoft.Extensions.DependencyInjection;
using Geekhub.EventHandler.Infrastructure.RedisAdapter.Microsoft.Extensions.DependencyInjection;
using Geekhub.EventHandler.Messaging;
using Serilog;
using Serilog.Formatting.Json;
using Wolverine;
using Wolverine.Kafka;
using Wolverine.Util;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSerilog((services, configuration) => configuration
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .WriteTo.Console(new JsonFormatter(renderMessage: true)));


builder.Services.AddSerilog((services, configuration) => configuration
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .WriteTo.Console(new JsonFormatter(renderMessage: true)));
builder.Services.AddRedisAdapter(options =>
    builder.Configuration.GetSection(RedisAdapterOptions.SectionName).Bind(options));

builder.Services.AddEmailAdapter(options =>
    builder.Configuration.GetSection(EmailAdapterOptions.SectionName).Bind(options));

builder.Services.AddNeo4JAdapter(options =>
    builder.Configuration.GetSection(Neo4JAdapterOptions.SectionName).Bind(options));
    
var bootstrapServers = builder.Configuration["KafkaAdapterOptions:BootstrapServers"];
var groupId = builder.Configuration["KafkaAdapterOptions:GroupId"];

if (string.IsNullOrWhiteSpace(bootstrapServers) || string.IsNullOrWhiteSpace(groupId))
{
    throw new InvalidOperationException(
        "Configure KafkaAdapterOptions:BootstrapServers e KafkaAdapterOptions:GroupId.");
}

builder.UseWolverine(options =>
{
    WolverineMessageNaming.InsertFirst<IncomingEventNaming>();

    options.UseKafka(bootstrapServers)
        .ConfigureConsumers(consumer =>
        {
            consumer.GroupId = groupId;
            consumer.AutoOffsetReset = AutoOffsetReset.Earliest;
        })
        .AutoProvision();

    options.ListenToKafkaTopic("account-created")
        .ProcessInline();

    options.ListenToKafkaTopic("email-changed")
        .ProcessInline();

    options.ListenToKafkaTopic("password-reset-requested")
        .ProcessInline();

    options.ListenToKafkaTopic("account-deleted")
        .ProcessInline();

    options.ListenToKafkaTopic("user-followed")
        .ProcessInline();

    options.ListenToKafkaTopic("media-list-guest-added")
        .ProcessInline();
});

var host = builder.Build();
await host.RunAsync();
