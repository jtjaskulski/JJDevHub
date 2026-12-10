using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Confluent.Kafka;

using EFCore.NamingConventions;

using Identity.Application.Ports;
using Identity.Application.UseCases;
using Identity.Application.UseCases.Commands;
using Identity.Application.UseCases.Handlers;
using Identity.Infrastructure.Adapters;
using Identity.Infrastructure.Messaging;

using JJDevHub.Shared.Kernel;
using JJDevHub.Testing;

using Learning.Application;
using Learning.Infrastructure.Persistence;
using Learning.Relay;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using Npgsql;

using Shouldly;

using IdentityReader = Identity.Infrastructure.Adapters.PostgresOutboxReader;
using LearningReader = Learning.Infrastructure.Adapters.PostgresOutboxReader;

namespace JJDevHub.Integration.Tests
{
    public sealed class RegistrationPathTests(KafkaBroker broker) : IClassFixture<KafkaBroker>
    {
        [Fact]
        [Trait("Category", "Integration")]
        public async Task Learning_confirmation_completes_registration_and_login()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var postgres = new Testcontainers.PostgreSql.PostgreSqlBuilder("postgres:18")
                .WithDatabase("identity_write")
                .Build();
            await postgres.StartAsync(cancellationToken);
            string identity = postgres.GetConnectionString();
            string learning = LearningConnection(identity);
            await CreateDatabaseAsync(identity, cancellationToken);
            await MigrateLearningAsync(learning, cancellationToken);

            await using var factory = new RegistrationFactory(identity);
            using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false,
            });
            IssuedInvite invite = await IssueAsync(factory, cancellationToken);
            const string password = "student-secret-phrase";
            const string email = "student@example.com";

            using HttpResponseMessage created = await client.PostAsJsonAsync(
                "/register",
                new { email, password, code = invite.Code },
                cancellationToken);
            string accepted = await created.Content.ReadAsStringAsync(cancellationToken);
            created.StatusCode.ShouldBe(HttpStatusCode.Accepted);
            using JsonDocument document = JsonDocument.Parse(accepted);
            Guid registrationId = document.RootElement.GetProperty("registrationId").GetGuid();

            await PublishIdentityAsync(identity, broker.Bootstrap, cancellationToken);
            await using ServiceProvider learningServices = LearningServices(learning);
            using IConsumer<string, string> learningConsumer = Learning.Infrastructure.Messaging.KafkaConsumerFactory.Create(
                broker.Bootstrap,
                Learning.Infrastructure.Messaging.EnrollmentConsumer.GroupName);
            var enrollment = new Learning.Infrastructure.Messaging.EnrollmentConsumer(
                learningServices.GetRequiredService<IServiceScopeFactory>(),
                learningConsumer,
                NullLogger<Learning.Infrastructure.Messaging.EnrollmentConsumer>.Instance);
            bool enrolled = await PollAsync(
                timeout => enrollment.PollOnceAsync(timeout, cancellationToken),
                cancellationToken);
            enrolled.ShouldBeTrue();

            await PublishLearningAsync(learning, cancellationToken);
            using IConsumer<string, string> identityConsumer = KafkaConsumerFactory.Create(
                broker.Bootstrap,
                CompleteRegistrationHandler.ConsumerName);
            var results = new RegistrationResultConsumer(
                factory.Services.GetRequiredService<IServiceScopeFactory>(),
                identityConsumer,
                NullLogger<RegistrationResultConsumer>.Instance);
            bool closed = await PollAsync(
                timeout => results.PollOnceAsync(timeout, cancellationToken),
                cancellationToken);
            closed.ShouldBeTrue();

            using HttpResponseMessage read = await client.GetAsync("/registrations/" + registrationId.ToString("D"), cancellationToken);
            string status = await read.Content.ReadAsStringAsync(cancellationToken);
            read.StatusCode.ShouldBe(HttpStatusCode.OK);
            status.Contains("Completed", StringComparison.Ordinal).ShouldBeTrue();
            status.Contains(password, StringComparison.Ordinal).ShouldBeFalse();

            using var form = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["email"] = email,
                ["password"] = password,
                ["returnUrl"] = "/",
            });
            using HttpResponseMessage login = await client.PostAsync("/account/login", form, cancellationToken);
            login.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        }

        private static async Task<bool> PollAsync(
            Func<TimeSpan, Task<bool>> poll,
            CancellationToken cancellationToken)
        {
            DateTimeOffset deadline = DateTimeOffset.UtcNow.AddSeconds(30);
            while (DateTimeOffset.UtcNow < deadline)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (await poll(TimeSpan.FromSeconds(5)))
                {
                    return true;
                }
            }

            return false;
        }

        private static async Task PublishIdentityAsync(string connectionString, string bootstrap, CancellationToken cancellationToken)
        {
            using IProducer<string, string> producer = KafkaProducerFactory.Create(bootstrap);
            var publisher = new IdentityOutboxPublisher(
                new IdentityReader(connectionString),
                new KafkaOutboxProducer(producer),
                TimeProvider.System,
                NullLogger<IdentityOutboxPublisher>.Instance);
            int published = await publisher.PublishOnceAsync(cancellationToken);
            published.ShouldBeGreaterThan(0);
        }

        private async Task PublishLearningAsync(string connectionString, CancellationToken cancellationToken)
        {
            using IProducer<string, string> producer = Learning.Infrastructure.Messaging.KafkaProducerFactory.Create(broker.Bootstrap);
            var publisher = new OutboxPublisher(
                new LearningReader(connectionString),
                new Learning.Infrastructure.Messaging.KafkaOutboxProducer(producer),
                new PublishResilience(new RelayResilienceOptions(), TimeProvider.System),
                TimeProvider.System,
                NullLogger<OutboxPublisher>.Instance,
                TimeSpan.FromMilliseconds(500));
            int published = await publisher.PublishOnceAsync(cancellationToken);
            published.ShouldBeGreaterThan(0);
        }

        private static ServiceProvider LearningServices(string connectionString)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddLearningApplication();
            services.AddLearningPersistence(connectionString);
            return services.BuildServiceProvider();
        }

        private static async Task<IssuedInvite> IssueAsync(RegistrationFactory factory, CancellationToken cancellationToken)
        {
            await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
            Result<IssuedInvite> issued = await scope.ServiceProvider.GetRequiredService<IssueInviteHandler>().HandleAsync(
                new IssueInviteCommand(),
                cancellationToken);
            issued.IsSuccess.ShouldBeTrue();
            return issued.Value;
        }

        private static async Task CreateDatabaseAsync(string identity, CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(identity);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand("CREATE DATABASE learning_write", connection);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        private static async Task MigrateLearningAsync(string connectionString, CancellationToken cancellationToken)
        {
            var options = new DbContextOptionsBuilder<LearningDbContext>()
                .UseNpgsql(connectionString)
                .UseSnakeCaseNamingConvention()
                .Options;
            await using var context = new LearningDbContext(options);
            await context.Database.MigrateAsync(cancellationToken);
        }

        private static string LearningConnection(string identity)
        {
            var builder = new NpgsqlConnectionStringBuilder(identity)
            {
                Database = "learning_write",
            };
            return builder.ConnectionString;
        }

        private sealed class RegistrationFactory(string connectionString) : WebApplicationFactory<Program>
        {
            protected override void ConfigureWebHost(IWebHostBuilder builder)
            {
                builder.UseSetting(WebHostDefaults.EnvironmentKey, "Development");
                builder.UseSetting("ConnectionStrings:identity-write", connectionString);
                builder.UseSetting("Identity:MigrateOnStartup", "true");
                builder.UseSetting("Identity:SeedClients", "false");
                builder.UseSetting("Identity:EphemeralKeys", "true");
                builder.UseSetting("Auth:Authority", JwksStub.Shared.Authority);
                builder.UseSetting("Auth:Issuer", JwksStub.Shared.Authority);
                builder.ConfigureAppConfiguration((_, configuration) =>
                {
                    configuration.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:identity-write"] = connectionString,
                        ["Identity:MigrateOnStartup"] = "true",
                        ["Identity:SeedClients"] = "false",
                        ["Identity:EphemeralKeys"] = "true",
                        ["Auth:Authority"] = JwksStub.Shared.Authority,
                        ["Auth:Issuer"] = JwksStub.Shared.Authority,
                    });
                });
            }
        }
    }
}
