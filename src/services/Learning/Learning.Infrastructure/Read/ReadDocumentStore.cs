using Npgsql;

using NpgsqlTypes;

namespace Learning.Infrastructure.Read
{
    public static class ReadDocumentStore
    {
        private const string UpsertSql =
            """
            INSERT INTO catalog_document (kind, slug, payload, visibility, updated_at, version)
            VALUES (@kind, @slug, @payload, @visibility, @updated_at, 1)
            ON CONFLICT (kind, slug) DO UPDATE
            SET payload = EXCLUDED.payload,
                visibility = EXCLUDED.visibility,
                updated_at = EXCLUDED.updated_at,
                version = catalog_document.version + 1
            WHERE @force OR catalog_document.updated_at <= EXCLUDED.updated_at
            """;

        public static async Task UpsertAsync(
            NpgsqlConnection connection,
            NpgsqlTransaction transaction,
            CatalogRow row,
            CancellationToken cancellationToken)
        {
            await using var command = new NpgsqlCommand(UpsertSql, connection, transaction);
            command.Parameters.Add(new NpgsqlParameter("kind", row.Kind));
            command.Parameters.Add(new NpgsqlParameter("slug", row.Slug));
            command.Parameters.Add(new NpgsqlParameter("payload", NpgsqlDbType.Jsonb) { Value = row.Payload });
            command.Parameters.Add(new NpgsqlParameter("visibility", row.Visibility));
            command.Parameters.Add(new NpgsqlParameter("updated_at", NpgsqlDbType.TimestampTz) { Value = row.UpdatedAt });
            command.Parameters.Add(new NpgsqlParameter("force", row.ForceUpdate));
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }
}