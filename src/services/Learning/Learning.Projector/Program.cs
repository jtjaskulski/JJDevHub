using Confluent.Kafka;

using Learning.Infrastructure.Messaging;
using Learning.Infrastructure.Read;
using Learning.Projector;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
ProjectorSettings settings = ProjectorSettings.Read(builder.Configuration);
await ReadSchema.ApplyAsync(settings.ReadConnectionString, CancellationToken.None);
builder.Services.AddSingleton<ICatalogProjection>(_ => new PostgresCatalogProjection(settings.ReadConnectionString));
builder.Services.AddSingleton(KafkaConsumerFactory.Create(settings.BootstrapServers));
builder.Services.AddSingleton(KafkaProducerFactory.Create(settings.BootstrapServers, KafkaConsumerFactory.GroupId));
builder.Services.AddSingleton<IDeadLetter>(serviceProvider =>
    new KafkaDeadLetter(serviceProvider.GetRequiredService<IProducer<string, string>>()));
builder.Services.AddHostedService(serviceProvider => new CatalogConsumer(
    serviceProvider.GetRequiredService<ICatalogProjection>(),
    serviceProvider.GetRequiredService<IDeadLetter>(),
    serviceProvider.GetRequiredService<IConsumer<string, string>>(),
    serviceProvider.GetRequiredService<ILogger<CatalogConsumer>>(),
    settings.MaxAttempts));
await builder.Build().RunAsync();