extern alias learning;

using System.Globalization;
using System.Net.Http.Headers;

using Confluent.Kafka;

using JJDevHub.Auth;
using JJDevHub.Testing;

using Learning.Application.Ports;
using Learning.Infrastructure.Adapters;
using Learning.Infrastructure.Health;
using Learning.Infrastructure.Messaging;
using Learning.Infrastructure.Read;
using Learning.Infrastructure.Telemetry;
using Learning.Projector;
using Learning.Relay;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using Npgsql;

using Testcontainers.PostgreSql;

namespace JJDevHub.Integration.Tests
{
    public sealed class LessonPublishStack : IAsyncLifetime
    {
        private const int RelayPollMs = 200;

        private PostgreSqlContainer? _postgres;

        private KafkaBroker? _broker;

        private LessonApiFactory? _factory;

        private IHost? _relay;

        private IHost? _projector;

        private HttpClient? _owner;

        private HttpClient? _anonymous;

        private HttpClient? _student;

        private HttpClient? _english;

        public HttpClient Owner => Required(_owner);

        public HttpClient Anonymous => Required(_anonymous);

        public HttpClient Student => Required(_student);

        public HttpClient English => Required(_english);

        public async ValueTask InitializeAsync()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            var postgres = new PostgreSqlBuilder("postgres:18")
                .WithDatabase("postgres")
                .Build();
            _postgres = postgres;
            await postgres.StartAsync(cancellationToken);
            string admin = postgres.GetConnectionString();
            await CreateDatabasesAsync(admin, cancellationToken);
            var broker = new KafkaBroker();
            _broker = broker;
            await broker.InitializeAsync();
            string write = Database(admin, "learning_write");
            string read = Database(admin, "learning_read");
            var factory = new LessonApiFactory(write, read, broker.Bootstrap, JwksStub.Shared.Authority);
            _factory = factory;
            _owner = Client(factory, JwksStub.Shared.Issue(AuthRules.Owner, "owner"), "pl");
            _anonymous = Client(factory, null, "pl");
            _student = Client(factory, JwksStub.Shared.Issue(AuthRules.Student, "student"), "pl");
            _english = Client(factory, null, "en");
            _relay = await StartRelayAsync(write, broker.Bootstrap, cancellationToken);
            _projector = await StartProjectorAsync(read, broker.Bootstrap, cancellationToken);
        }

        public async ValueTask DisposeAsync()
        {
            _owner?.Dispose();
            _anonymous?.Dispose();
            _student?.Dispose();
            _english?.Dispose();
            if (_factory is not null)
            {
                await _factory.DisposeAsync();
            }

            await StopAsync(_projector);
            await StopAsync(_relay);
            if (_broker is not null)
            {
                await _broker.DisposeAsync();
            }

            if (_postgres is not null)
            {
                await _postgres.DisposeAsync();
            }
        }

        private static HttpClient Client(WebApplicationFactory<learning::Program> factory, string? token, string language)
        {
            HttpClient client = factory.CreateClient();
            client.DefaultRequestHeaders.AcceptLanguage.ParseAdd(language);
            if (token is null)
            {
                return client;
            }

            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return client;
        }

        private static HttpClient Required(HttpClient? client)
        {
            if (client is null)
            {
                throw new InvalidOperationException("Host lekcji nie wystartował.");
            }

            return client;
        }

        private static async Task CreateDatabasesAsync(string connectionString, CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await ExecuteAsync(connection, "CREATE DATABASE learning_write", cancellationToken);
            await ExecuteAsync(connection, "CREATE DATABASE learning_read", cancellationToken);
        }

        private static async Task ExecuteAsync(
            NpgsqlConnection connection,
            string sql,
            CancellationToken cancellationToken)
        {
            await using var command = new NpgsqlCommand(sql, connection);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        private static string Database(string connectionString, string database)
        {
            var builder = new NpgsqlConnectionStringBuilder(connectionString)
            {
                Database = database,
            };
            return builder.ConnectionString;
        }

        private static async Task<IHost> StartRelayAsync(
            string write,
            string bootstrap,
            CancellationToken cancellationToken)
        {
            HostApplicationBuilder builder = Host.CreateApplicationBuilder(Settings("Learning.Relay"));
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:learning-write"] = write,
                ["Kafka:BootstrapServers"] = bootstrap,
                ["Relay:PollIntervalMs"] = RelayPollMs.ToString(CultureInfo.InvariantCulture),
            });
            string connectionString = RequiredSetting(
                builder.Configuration.GetConnectionString("learning-write"),
                "learning-write");
            string servers = RequiredSetting(builder.Configuration["Kafka:BootstrapServers"], "Kafka:BootstrapServers");
            int pollIntervalMs = builder.Configuration.GetValue("Relay:PollIntervalMs", RelayPollMs);
            if (pollIntervalMs < 1)
            {
                throw new InvalidOperationException("Zły Relay:PollIntervalMs.");
            }

            RelayResilienceOptions resilience = RelayResilienceOptions.Read(builder.Configuration);
            builder.AddLearningTelemetry();
            builder.Services.TryAddSingleton(TimeProvider.System);
            LearningHealthChecks.AddSelf(builder.Services);
            LearningHealthChecks.AddWrite(builder.Services, connectionString);
            builder.Services.AddSingleton<IOutboxReader>(_ => new PostgresOutboxReader(connectionString));
            builder.Services.AddLearningRelayMessaging(servers);
            builder.Services.AddSingleton(serviceProvider => new PublishResilience(
                resilience,
                serviceProvider.GetRequiredService<TimeProvider>()));
            builder.Services.AddHostedService(serviceProvider => new OutboxPublisher(
                serviceProvider.GetRequiredService<IOutboxReader>(),
                serviceProvider.GetRequiredService<IOutboxProducer>(),
                serviceProvider.GetRequiredService<PublishResilience>(),
                serviceProvider.GetRequiredService<TimeProvider>(),
                serviceProvider.GetRequiredService<ILogger<OutboxPublisher>>(),
                TimeSpan.FromMilliseconds(pollIntervalMs)));
            return await StartAsync(builder, cancellationToken);
        }

        private static async Task<IHost> StartProjectorAsync(
            string read,
            string bootstrap,
            CancellationToken cancellationToken)
        {
            HostApplicationBuilder builder = Host.CreateApplicationBuilder(Settings("Learning.Projector"));
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:learning-read"] = read,
                ["Kafka:BootstrapServers"] = bootstrap,
                ["Projector:MaxAttempts"] = "5",
            });
            builder.AddLearningTelemetry();
            builder.Services.TryAddSingleton(TimeProvider.System);
            ProjectorSettings settings = ProjectorSettings.Read(builder.Configuration);
            await ReadSchema.ApplyAsync(settings.ReadConnectionString, cancellationToken);
            builder.Services.AddSingleton<ICatalogProjection>(_ => new PostgresCatalogProjection(settings.ReadConnectionString));
            LearningHealthChecks.AddSelf(builder.Services);
            LearningHealthChecks.AddRead(builder.Services, settings.ReadConnectionString);
            LearningHealthChecks.AddKafka(builder.Services, settings.BootstrapServers);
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
            return await StartAsync(builder, cancellationToken);
        }

        private static async Task<IHost> StartAsync(HostApplicationBuilder builder, CancellationToken cancellationToken)
        {
            IHost host = builder.Build();
            await host.StartAsync(cancellationToken);
            return host;
        }

        private static HostApplicationBuilderSettings Settings(string name)
        {
            return new HostApplicationBuilderSettings
            {
                ApplicationName = name,
                ContentRootPath = AppContext.BaseDirectory,
            };
        }

        private static string RequiredSetting(string? value, string key)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException($"Brak {key}.");
            }

            return value;
        }

        private static async Task StopAsync(IHost? host)
        {
            if (host is null)
            {
                return;
            }

            await host.StopAsync();
            host.Dispose();
        }

        private sealed class LessonApiFactory(string write, string read, string bootstrap, string authority)
            : WebApplicationFactory<learning::Program>
        {
            protected override void ConfigureWebHost(IWebHostBuilder builder)
            {
                builder.UseSetting(WebHostDefaults.EnvironmentKey, "Development");
                builder.UseSetting("ConnectionStrings:learning-write", write);
                builder.UseSetting("ConnectionStrings:learning-read", read);
                builder.UseSetting("Kafka:BootstrapServers", bootstrap);
                builder.UseSetting("Auth:Authority", authority);
                builder.UseSetting("Learning:MigrateOnStartup", "true");
                builder.ConfigureAppConfiguration((_, configuration) =>
                {
                    configuration.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:learning-write"] = write,
                        ["ConnectionStrings:learning-read"] = read,
                        ["Kafka:BootstrapServers"] = bootstrap,
                        ["Auth:Authority"] = authority,
                        ["Learning:MigrateOnStartup"] = "true",
                    });
                });
            }
        }
    }
}