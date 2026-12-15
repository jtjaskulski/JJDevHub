using Confluent.Kafka;

using Cv.Infrastructure.Read;
using Cv.Projector;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
ProjectorSettings settings = ProjectorSettings.Read(builder.Configuration);
await CvReadSchema.ApplyAsync(settings.ReadConnectionString, CancellationToken.None);
IConsumer<string, string> learning = new ConsumerBuilder<string, string>(CvConsumerConfig.Create(settings.BootstrapServers)).Build();
IConsumer<string, string> sections = new ConsumerBuilder<string, string>(
    CvConsumerConfig.Create(settings.BootstrapServers, CvReadSchema.SectionConsumerName)).Build();
builder.Services.AddKeyedSingleton<IConsumer<string, string>>("cv-learning", learning);
builder.Services.AddKeyedSingleton<IConsumer<string, string>>("cv-sections", sections);
builder.Services.AddHostedService(_ => new LearningIntegrationConsumer(learning, settings.ReadConnectionString));
builder.Services.AddHostedService(provider => new SectionConsumer(
    sections,
    settings.ReadConnectionString,
    provider.GetRequiredService<ILogger<SectionConsumer>>()));
await builder.Build().RunAsync();