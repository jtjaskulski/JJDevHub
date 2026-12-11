using System.Security.Cryptography;

using Confluent.Kafka;

using DotNet.Testcontainers.Containers;

using EFCore.NamingConventions;

using Learning.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

using Npgsql;

using Testcontainers.Kafka;
using Testcontainers.PostgreSql;

namespace Learning.Relay.Tests
{
    public sealed class RelayStack : IAsyncLifetime
    {
        private PostgreSqlContainer? _postgres;
        private KafkaContainer? _kafka;
        private string? _write;

        public string Write
        {
            get
            {
                if (_write is null)
                {
                    throw new InvalidOperationException("Baza nie wystartowała.");
                }

                return _write;
            }
        }

        public string Bootstrap
        {
            get
            {
                KafkaContainer kafka = RequiredKafka();
                return $"{kafka.Hostname}:{kafka.GetMappedPublicPort(KafkaBuilder.KafkaPort)}";
            }
        }

        public async ValueTask InitializeAsync()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            (PostgreSqlContainer postgres, string password) = await StartPostgresAsync(cancellationToken);
            _postgres = postgres;
            try
            {
                _write = WriteConnection(postgres, password);
                await MigrateAsync(_write, cancellationToken);
                _kafka = await StartKafkaAsync(cancellationToken);
                await CreateTopicsAsync(cancellationToken);
            }
            catch
            {
                await DisposeAsync();
                throw;
            }
        }

        public async ValueTask DisposeAsync()
        {
            if (_kafka is not null)
            {
                await _kafka.DisposeAsync();
                _kafka = null;
            }

            if (_postgres is not null)
            {
                await _postgres.DisposeAsync();
                _postgres = null;
            }
        }

        private async Task CreateTopicsAsync(CancellationToken cancellationToken)
        {
            KafkaContainer kafka = RequiredKafka();
            string bootstrap = kafka.IpAddress + ":" + KafkaBuilder.BrokerPort;
            ExecResult result = await kafka.ExecAsync(
                ["/bin/bash", "/create-topics.sh", bootstrap],
                cancellationToken);
            if (result.ExitCode is not long code || code != 0)
            {
                throw new InvalidOperationException($"Skrypt topiców: {result.Stdout}{result.Stderr}");
            }
        }

        private KafkaContainer RequiredKafka()
        {
            if (_kafka is null)
            {
                throw new InvalidOperationException("Broker nie wystartował.");
            }

            return _kafka;
        }

        private static async Task<(PostgreSqlContainer Container, string Password)> StartPostgresAsync(
            CancellationToken cancellationToken)
        {
            string script = Path.Combine(AppContext.BaseDirectory, "001_databases.sql");
            if (!File.Exists(script))
            {
                throw new InvalidOperationException("Brak skryptu baz.");
            }

            string learningWritePassword = RandomNumberGenerator.GetHexString(32);
            string learningReadPassword = RandomNumberGenerator.GetHexString(32);
            PostgreSqlBuilder postgres = new PostgreSqlBuilder("postgres:18")
                .WithResourceMapping(
                    new FileInfo(script),
                    new FileInfo("/docker-entrypoint-initdb.d/001_databases.sql"));
            foreach (KeyValuePair<string, string> password in DatabasePasswords(learningWritePassword, learningReadPassword))
            {
                postgres = postgres.WithEnvironment(password.Key, password.Value);
            }

            PostgreSqlContainer container = postgres.Build();
            await container.StartAsync(cancellationToken);
            return (container, learningWritePassword);
        }

        private static string WriteConnection(PostgreSqlContainer container, string password)
        {
            var builder = new NpgsqlConnectionStringBuilder
            {
                Host = container.Hostname,
                Port = container.GetMappedPublicPort(5432),
                Database = "learning_write",
                Username = "learning_write_owner",
                Password = password,
            };
            return builder.ConnectionString;
        }

        private static async Task MigrateAsync(string connectionString, CancellationToken cancellationToken)
        {
            var options = new DbContextOptionsBuilder<LearningDbContext>()
                .UseNpgsql(connectionString)
                .UseSnakeCaseNamingConvention()
                .Options;
            await using var context = new LearningDbContext(options);
            await context.Database.MigrateAsync(cancellationToken);
        }

        private static async Task<KafkaContainer> StartKafkaAsync(CancellationToken cancellationToken)
        {
            string script = Path.Combine(AppContext.BaseDirectory, "create-topics.sh");
            if (!File.Exists(script))
            {
                throw new InvalidOperationException("Brak skryptu topiców.");
            }

            KafkaContainer container = new KafkaBuilder("apache/kafka:4.4.0")
                .WithKRaft()
                .WithEnvironment("KAFKA_AUTO_CREATE_TOPICS_ENABLE", "false")
                .WithResourceMapping(new FileInfo(script), new FileInfo("/create-topics.sh"))
                .Build();
            await container.StartAsync(cancellationToken);
            return container;
        }

        private static Dictionary<string, string> DatabasePasswords(string learningWritePassword, string learningReadPassword)
        {
            string[] names =
            [
                "IDENTITY_WRITE_PASSWORD",
                "IDENTITY_READ_PASSWORD",
                "NEWS_WRITE_PASSWORD",
                "NEWS_READ_PASSWORD",
                "LEARNING_WRITE_PASSWORD",
                "LEARNING_READ_PASSWORD",
                "CV_WRITE_PASSWORD",
                "CV_READ_PASSWORD",
                "CONTACT_WRITE_PASSWORD",
                "CONTACT_READ_PASSWORD",
            ];
            var passwords = new Dictionary<string, string>();
            foreach (string name in names)
            {
                if (name == "LEARNING_WRITE_PASSWORD")
                {
                    passwords[name] = learningWritePassword;
                    continue;
                }

                if (name == "LEARNING_READ_PASSWORD")
                {
                    passwords[name] = learningReadPassword;
                    continue;
                }

                passwords[name] = RandomNumberGenerator.GetHexString(32);
            }

            return passwords;
        }
    }
}