using System.Security.Cryptography;
using System.Text.Json;

using JJDevHub.Testing;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

using Npgsql;

using NpgsqlTypes;

using Testcontainers.PostgreSql;

namespace News.Api.Tests
{
    public sealed class NewsReadPostgres : IAsyncLifetime
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        private PostgreSqlContainer? _container;
        private ReadHost? _readHost;
        private WriteHost? _writeHost;

        public string ReadConnection { get; private set; } = "";

        public string WriteConnection { get; private set; } = "";

        public IServiceProvider ReadServices
        {
            get
            {
                if (_readHost is null)
                {
                    throw new InvalidOperationException("Brak hosta odczytu.");
                }

                return _readHost.Services;
            }
        }

        public HttpClient CreateReadClient()
        {
            if (_readHost is null)
            {
                throw new InvalidOperationException("Brak hosta odczytu.");
            }

            return _readHost.CreateClient();
        }

        public HttpClient CreateWriteClient()
        {
            if (_writeHost is null)
            {
                throw new InvalidOperationException("Brak hosta zapisu.");
            }

            return _writeHost.CreateClient();
        }

        public async ValueTask InitializeAsync()
        {
            string newsWritePassword = RandomNumberGenerator.GetHexString(32);
            string newsReadPassword = RandomNumberGenerator.GetHexString(32);
            _container = Build(newsWritePassword, newsReadPassword);
            await _container.StartAsync();
            WriteConnection = ConnectionString(_container, "news_write", "news_write_owner", newsWritePassword);
            ReadConnection = ConnectionString(_container, "news_read", "news_read_owner", newsReadPassword);
            _readHost = new ReadHost(ReadConnection);
            _writeHost = new WriteHost(WriteConnection, ReadConnection);
            _ = _readHost.Services;
            _ = _writeHost.Services;
        }

        public async ValueTask DisposeAsync()
        {
            if (_readHost is not null)
            {
                await _readHost.DisposeAsync();
            }

            if (_writeHost is not null)
            {
                await _writeHost.DisposeAsync();
            }

            if (_container is not null)
            {
                await _container.DisposeAsync();
            }
        }

        public async Task ClearAsync(CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(ReadConnection);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand("DELETE FROM article_document", connection);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task InsertAsync(
            string slug,
            string titlePl,
            string titleEn,
            string bodyPl,
            string bodyEn,
            string visibility,
            int version,
            bool published,
            CancellationToken cancellationToken)
        {
            string payload = JsonSerializer.Serialize(
                new
                {
                    slug,
                    titlePl,
                    titleEn,
                    bodyPl,
                    bodyEn,
                    visibility,
                    isPublished = published,
                    publishedAt = (DateTimeOffset?)null,
                    occurredAt = DateTimeOffset.UnixEpoch,
                    version,
                },
                Json);
            await using var connection = new NpgsqlConnection(ReadConnection);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(
                """
                INSERT INTO article_document (slug, payload, visibility, version, updated_at)
                VALUES (@slug, @payload, @visibility, @version, @updated_at)
                """,
                connection);
            command.Parameters.Add(new NpgsqlParameter("slug", slug));
            command.Parameters.Add(new NpgsqlParameter("payload", NpgsqlDbType.Jsonb) { Value = payload });
            command.Parameters.Add(new NpgsqlParameter("visibility", visibility));
            command.Parameters.Add(new NpgsqlParameter("version", version));
            command.Parameters.Add(new NpgsqlParameter("updated_at", NpgsqlDbType.TimestampTz) { Value = DateTimeOffset.UnixEpoch });
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<long> CountDocumentsAsync(string slug, CancellationToken cancellationToken)
        {
            return await CountAsync(ReadConnection, "SELECT COUNT(*) FROM article_document WHERE slug = @slug", slug, cancellationToken);
        }

        public async Task<long> CountStreamsAsync(string slug, CancellationToken cancellationToken)
        {
            return await CountAsync(WriteConnection, "SELECT COUNT(*) FROM article_streams WHERE slug = @slug", slug, cancellationToken);
        }

        private static async Task<long> CountAsync(
            string connectionString,
            string sql,
            string slug,
            CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.Add(new NpgsqlParameter("slug", slug));
            object? scalar = await command.ExecuteScalarAsync(cancellationToken);
            if (scalar is not long count)
            {
                throw new InvalidOperationException("Brak liczby wierszy.");
            }

            return count;
        }

        private static PostgreSqlContainer Build(string newsWritePassword, string newsReadPassword)
        {
            string script = Path.Combine(AppContext.BaseDirectory, "001_databases.sql");
            if (!File.Exists(script))
            {
                throw new InvalidOperationException("Brak skryptu baz.");
            }

            PostgreSqlBuilder postgres = new PostgreSqlBuilder("postgres:18")
                .WithResourceMapping(new FileInfo(script), new FileInfo("/docker-entrypoint-initdb.d/001_databases.sql"));
            foreach (KeyValuePair<string, string> password in DatabasePasswords(newsWritePassword, newsReadPassword))
            {
                postgres = postgres.WithEnvironment(password.Key, password.Value);
            }

            return postgres.Build();
        }

        private static Dictionary<string, string> DatabasePasswords(string newsWritePassword, string newsReadPassword)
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
                if (name == "NEWS_WRITE_PASSWORD")
                {
                    passwords[name] = newsWritePassword;
                    continue;
                }

                if (name == "NEWS_READ_PASSWORD")
                {
                    passwords[name] = newsReadPassword;
                    continue;
                }

                passwords[name] = RandomNumberGenerator.GetHexString(32);
            }

            return passwords;
        }

        private static string ConnectionString(PostgreSqlContainer container, string database, string username, string password)
        {
            var builder = new NpgsqlConnectionStringBuilder
            {
                Host = container.Hostname,
                Port = container.GetMappedPublicPort(5432),
                Database = database,
                Username = username,
                Password = password,
            };
            return builder.ConnectionString;
        }

        private sealed class ReadHost(string readConnection) : WebApplicationFactory<Program>
        {
            protected override void ConfigureWebHost(IWebHostBuilder builder)
            {
                builder.UseEnvironment("Production");
                builder.UseSetting("News:Memory", "true");
                builder.UseSetting("ConnectionStrings:news-write", "");
                builder.UseSetting("ConnectionStrings:news-read", readConnection);
                builder.UseSetting("Auth:Authority", JwksStub.Shared.Authority);
            }
        }

        private sealed class WriteHost(string writeConnection, string readConnection) : WebApplicationFactory<Program>
        {
            protected override void ConfigureWebHost(IWebHostBuilder builder)
            {
                builder.UseSetting("News:Memory", "false");
                builder.UseSetting("ConnectionStrings:news-write", writeConnection);
                builder.UseSetting("ConnectionStrings:news-read", readConnection);
                builder.UseSetting("Auth:Authority", JwksStub.Shared.Authority);
            }
        }
    }
}