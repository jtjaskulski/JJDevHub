using Confluent.Kafka;

using Learning.Infrastructure.Health;
using Learning.Infrastructure.Messaging;
using Learning.Infrastructure.Read;
using Learning.Infrastructure.Telemetry;
using Learning.Projector;

using Microsoft.Extensions.DependencyInjection.Extensions;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
builder.AddLearningTelemetry();
builder.Services.TryAddSingleton(TimeProvider.System);
ProjectorSettings settings = ProjectorSettings.Read(builder.Configuration);
await ReadSchema.ApplyAsync(settings.ReadConnectionString, CancellationToken.None);
builder.Services.AddSingleton<ICatalogProjection>(_ => new PostgresCatalogProjection(settings.ReadConnectionString));
LearningHealthChecks.AddSelf(builder.Services);
LearningHealthChecks.AddRead(builder.Services, settings.ReadConnectionString);
LearningHealthChecks.AddKafka(builder.Services, settings.BootstrapServers);
LearningHealthChecks.AddProbe(builder.Services, builder.Configuration);
builder.Services.AddSingleton(KafkaConsumerFactory.Create(settings.BootstrapServers));
builder.Services.AddSingleton(KafkaProducerFactory.Create(settings.BootstrapServers, KafkaConsumerFactory.GroupId));
builder.Services.AddSingleton<IDeadLetter>(serviceProvider =>
    new KafkaDeadLetter(serviceProvider.GetRequiredService<IProducer<string, string>>()));
builder.Services.AddHostedService(serviceProvider => new CatalogConsumer(
    serviceProvider.GetRequiredService<ICatalogProjection>(),
    serviceProvider.GetRequiredService<IDeadLetter>(),
    serviceProvider.GetRequiredService<IConsumer<string, string>>(),
    serviceProvider.GetRequiredService<ILogger<CatalogConsumer>>(),
    serviceProvider.GetRequiredService<TimeProvider>(),
    settings.MaxAttempts));
await builder.Build().RunAsync();