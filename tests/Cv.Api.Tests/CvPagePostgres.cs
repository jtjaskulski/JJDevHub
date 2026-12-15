using System.Net.Http.Headers;
using System.Text.Json;

using JJDevHub.Auth;
using JJDevHub.EventStore;
using JJDevHub.Testing;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

using Npgsql;

using NpgsqlTypes;

using Testcontainers.PostgreSql;

namespace Cv.Api.Tests
{
    public sealed class CvPagePostgres : IAsyncLifetime
    {
        private PostgreSqlContainer? _postgres;

        private PageHost? _host;

        public string ConnectionString { get; private set; } = "";

        public IServiceProvider Services
        {
            get
            {
                if (_host is null)
                {
                    throw new InvalidOperationException("Brak hosta odczytu.");
                }

                return _host.Services;
            }
        }

        public HttpClient CreateClient()
        {
            if (_host is null)
            {
                throw new InvalidOperationException("Brak hosta odczytu.");
            }

            return _host.CreateClient();
        }

        public async ValueTask InitializeAsync()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            PostgreSqlContainer postgres = new PostgreSqlBuilder("postgres:18").Build();
            _postgres = postgres;
            try
            {
                await postgres.StartAsync(cancellationToken);
                ConnectionString = postgres.GetConnectionString();
                _host = new PageHost(ConnectionString);
                _ = _host.Services;
            }
            catch
            {
                await DisposeAsync();
                throw;
            }
        }

        public async ValueTask DisposeAsync()
        {
            if (_host is not null)
            {
                await _host.DisposeAsync();
            }

            if (_postgres is not null)
            {
                await _postgres.DisposeAsync();
            }
        }

        public async Task ClearAsync(CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(ConnectionString);
            await connection.OpenAsync(cancellationToken);
            await using var sections = new NpgsqlCommand("DELETE FROM section_document", connection);
            await sections.ExecuteNonQueryAsync(cancellationToken);
            await using var copies = new NpgsqlCommand("DELETE FROM technology_copy", connection);
            await copies.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task InsertSectionAsync(
            string kind,
            Guid id,
            string payload,
            bool hidden,
            bool removed,
            int version,
            CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(ConnectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(
                """
                INSERT INTO section_document (kind, id, payload, hidden, removed, version)
                VALUES (@kind, @id, @payload, @hidden, @removed, @version)
                """,
                connection);
            command.Parameters.Add(new NpgsqlParameter("kind", kind));
            command.Parameters.Add(new NpgsqlParameter("id", id));
            command.Parameters.Add(new NpgsqlParameter("payload", NpgsqlDbType.Jsonb) { Value = payload });
            command.Parameters.Add(new NpgsqlParameter("hidden", hidden));
            command.Parameters.Add(new NpgsqlParameter("removed", removed));
            command.Parameters.Add(new NpgsqlParameter("version", version));
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task InsertCopyAsync(
            string slug,
            string namePl,
            string nameEn,
            bool deleted,
            int stateVersion,
            CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(ConnectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(
                """
                INSERT INTO technology_copy (slug, name_pl, name_en, deleted, state_version)
                VALUES (@slug, @name_pl, @name_en, @deleted, @state_version)
                """,
                connection);
            command.Parameters.Add(new NpgsqlParameter("slug", slug));
            command.Parameters.Add(new NpgsqlParameter("name_pl", namePl));
            command.Parameters.Add(new NpgsqlParameter("name_en", nameEn));
            command.Parameters.Add(new NpgsqlParameter("deleted", deleted));
            command.Parameters.Add(new NpgsqlParameter("state_version", stateVersion));
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        private sealed class PageHost(string readConnection) : WebApplicationFactory<Program>
        {
            protected override void ConfigureWebHost(IWebHostBuilder builder)
            {
                builder.UseEnvironment("Production");
                builder.UseSetting("Cv:Memory", "true");
                builder.UseSetting("ConnectionStrings:cv-write", "");
                builder.UseSetting("ConnectionStrings:cv-read", readConnection);
                builder.UseSetting("Auth:Authority", JwksStub.Shared.Authority);
            }
        }
    }

    internal static class CvPageClient
    {
        public static async Task<HttpResponseMessage> GetAsync(HttpClient client, string path, string? role, CancellationToken cancellationToken)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            if (role is not null)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", JwksStub.Shared.Issue(role, role));
            }

            return await client.SendAsync(request, cancellationToken);
        }

        public static string Json(object payload)
        {
            return JsonSerializer.Serialize(payload);
        }
    }
}