extern alias learning;

using System.Text.Json;

using JJDevHub.Testing;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

using Npgsql;

using NpgsqlTypes;

using Shouldly;

using Testcontainers.PostgreSql;

namespace JJDevHub.Performance.Tests
{
    [Collection(nameof(PerformanceCollection))]
    public sealed class LessonReadLatencyTests
    {
        private const string LessonSlug = "latency-lesson";

        private const int Warmup = 10;

        private const int Measured = 100;

        private const int Concurrency = 10;

        private const long ThresholdMilliseconds = 300;

        [Fact]
        [Trait("Category", "Performance")]
        public async Task Lesson_read_p95_is_under_threshold()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var postgres = new PostgreSqlBuilder("postgres:18").Build();
            await postgres.StartAsync(cancellationToken);
            string readConnection = postgres.GetConnectionString();
            await using var factory = new LessonFactory(readConnection);
            using HttpClient client = factory.CreateClient();
            await InsertLessonAsync(readConnection, cancellationToken);

            (long p95, int samples) = await Probe.MeasureAsync(
                token => client.GetAsync($"/lessons/{LessonSlug}", token),
                Warmup,
                Measured,
                Concurrency,
                cancellationToken);

            Console.WriteLine($"p95 lesson-read {p95}");
            samples.ShouldBe(Measured);
            Probe.IsUnder(p95, ThresholdMilliseconds).ShouldBeTrue($"p95 {p95}");
        }

        private static async Task InsertLessonAsync(string connectionString, CancellationToken cancellationToken)
        {
            const string sql =
                """
                INSERT INTO catalog_document (kind, slug, payload, visibility, updated_at, version)
                VALUES ('lesson', @slug, @payload, 'public', now(), 1)
                """;
            string payload = JsonSerializer.Serialize(new
            {
                courseSlug = "latency-course",
                titlePl = "Opóźnienie",
                titleEn = "Latency",
                bodyPl = "Akapit.",
                bodyEn = "Paragraph.",
                order = 1,
                level = "beginner",
            });
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.Add(new NpgsqlParameter("slug", LessonSlug));
            command.Parameters.Add(new NpgsqlParameter("payload", NpgsqlDbType.Jsonb) { Value = payload });
            int inserted = await command.ExecuteNonQueryAsync(cancellationToken);
            if (inserted != 1)
            {
                throw new InvalidOperationException("Brak dokumentu lekcji.");
            }
        }

        private sealed class LessonFactory(string readConnection) : WebApplicationFactory<learning::Program>
        {
            private const string WriteConnection = "Host=127.0.0.1;Port=1;Database=learning_write;Username=learning;Password=learning";

            protected override void ConfigureWebHost(IWebHostBuilder builder)
            {
                builder.ConfigureLogging(logging => logging.ClearProviders());
                builder.UseEnvironment("Production");
                builder.UseSetting("ConnectionStrings:learning-write", WriteConnection);
                builder.UseSetting("ConnectionStrings:learning-read", readConnection);
                builder.UseSetting("Kafka:BootstrapServers", "");
                builder.UseSetting("Auth:Authority", JwksStub.Shared.Authority);
                builder.UseSetting("Learning:MigrateOnStartup", "false");
                builder.ConfigureAppConfiguration((_, configuration) =>
                {
                    configuration.AddInMemoryCollection(Settings());
                });
            }

            private Dictionary<string, string?> Settings()
            {
                return new Dictionary<string, string?>
                {
                    ["ConnectionStrings:learning-write"] = WriteConnection,
                    ["ConnectionStrings:learning-read"] = readConnection,
                    ["Kafka:BootstrapServers"] = "",
                    ["Auth:Authority"] = JwksStub.Shared.Authority,
                    ["Learning:MigrateOnStartup"] = "false",
                };
            }
        }
    }
}