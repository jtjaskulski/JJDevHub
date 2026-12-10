using System.Security.Cryptography;

using DotNet.Testcontainers.Containers;

using Learning.Infrastructure.Read;

using Npgsql;

using Testcontainers.Kafka;
using Testcontainers.PostgreSql;

namespace Learning.Projector.Tests
{
    public sealed class ProjectorStack : IAsyncLifetime
    {
        private PostgreSqlContainer? _postgres;

        private KafkaContainer? _kafka;

        public string Read { get; private set; } = "";

        public string Bootstrap { get; private set; } = "";

        public async ValueTask InitializeAsync()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            string script = Path.Combine(AppContext.BaseDirectory, "001_databases.sql");
            string topics = Path.Combine(AppContext.BaseDirectory, "create-topics.sh");
            if (!File.Exists(script) || !File.Exists(topics))
            {
                throw new InvalidOperationException("Brak skryptu baz albo topiców.");
            }

            string learningReadPassword = RandomNumberGenerator.GetHexString(32);
            PostgreSqlBuilder postgres = new PostgreSqlBuilder("postgres:18")
                .WithResourceMapping(new FileInfo(script), new FileInfo("/docker-entrypoint-initdb.d/001_databases.sql"));
            foreach (KeyValuePair<string, string> password in DatabasePasswords(learningReadPassword))
            {
                postgres = postgres.WithEnvironment(password.Key, password.Value);
            }

            PostgreSqlContainer postgresContainer = postgres.Build();
            KafkaContainer kafkaContainer = new KafkaBuilder("apache/kafka:4.4.0")
                .WithKRaft()
                .WithEnvironment("KAFKA_AUTO_CREATE_TOPICS_ENABLE", "false")
                .WithEnvironment("KAFKA_GROUP_INITIAL_REBALANCE_DELAY_MS", "0")
                .WithResourceMapping(new FileInfo(topics), new FileInfo("/create-topics.sh"))
                .Build();
            _postgres = postgresContainer;
            _kafka = kafkaContainer;
            try
            {
                await Task.WhenAll(
                    postgresContainer.StartAsync(cancellationToken),
                    kafkaContainer.StartAsync(cancellationToken));
                Read = ConnectionString(postgresContainer, learningReadPassword);
                Bootstrap = kafkaContainer.Hostname + ":" + kafkaContainer.GetMappedPublicPort(KafkaBuilder.KafkaPort);
                await Task.WhenAll(
                    CreateTopicsAsync(kafkaContainer, cancellationToken),
                    ReadSchema.ApplyAsync(Read, cancellationToken));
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
            }

            if (_postgres is not null)
            {
                await _postgres.DisposeAsync();
            }
        }

        private static async Task CreateTopicsAsync(KafkaContainer container, CancellationToken cancellationToken)
        {
            string bootstrap = container.IpAddress + ":" + KafkaBuilder.BrokerPort;
            ExecResult result = await container.ExecAsync(["/bin/bash", "/create-topics.sh", bootstrap], cancellationToken);
            if (result.ExitCode is not long code || code != 0)
            {
                throw new InvalidOperationException($"Skrypt topiców: {result.Stdout}{result.Stderr}");
            }
        }

        private static Dictionary<string, string> DatabasePasswords(string learningReadPassword)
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
                if (name == "LEARNING_READ_PASSWORD")
                {
                    passwords[name] = learningReadPassword;
                    continue;
                }

                passwords[name] = RandomNumberGenerator.GetHexString(32);
            }

            return passwords;
        }

        private static string ConnectionString(PostgreSqlContainer container, string password)
        {
            var builder = new NpgsqlConnectionStringBuilder
            {
                Host = container.Hostname,
                Port = container.GetMappedPublicPort(5432),
                Database = "learning_read",
                Username = "learning_read_owner",
                Password = password,
            };
            return builder.ConnectionString;
        }
    }
}