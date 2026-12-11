using Confluent.Kafka;

using Cv.Infrastructure.Read;
using Cv.Projector;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
ProjectorSettings settings = ProjectorSettings.Read(builder.Configuration);
await CvReadSchema.ApplyAsync(settings.ReadConnectionString, CancellationToken.None);
builder.Services.AddSingleton(new ConsumerBuilder<string, string>(CvConsumerConfig.Create(settings.BootstrapServers)).Build());
builder.Services.AddHostedService(provider => new LearningIntegrationConsumer(
    provider.GetRequiredService<IConsumer<string, string>>(),
    settings.ReadConnectionString));
await builder.Build().RunAsync();