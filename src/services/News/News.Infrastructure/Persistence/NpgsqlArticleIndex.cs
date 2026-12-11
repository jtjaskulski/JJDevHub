using JJDevHub.Shared.Kernel;

using News.Application.Ports;

using Npgsql;

namespace News.Infrastructure.Persistence
{
    public sealed class NpgsqlArticleIndex(NewsWrite write) : IArticleIndex
    {
        private const string FindSql =
            """
            SELECT article_id, stream_id
            FROM article_streams
            WHERE slug = @slug
            """;

        private const string InsertSql =
            """
            INSERT INTO article_streams (slug, article_id, stream_id)
            VALUES (@slug, @article_id, @stream_id)
            """;

        public async Task<ArticlePointer?> FindAsync(string slug, CancellationToken cancellationToken)
        {
            NpgsqlConnection connection = await write.ConnectionAsync(cancellationToken);
            await using var command = new NpgsqlCommand(FindSql, connection, write.Transaction);
            command.Parameters.Add(new NpgsqlParameter("slug", slug));
            await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return new ArticlePointer(slug, reader.GetGuid(0), reader.GetString(1));
        }

        public async Task<Result> InsertAsync(ArticlePointer pointer, CancellationToken cancellationToken)
        {
            NpgsqlTransaction transaction = await write.TransactionAsync(cancellationToken);
            try
            {
                await using var command = new NpgsqlCommand(InsertSql, await write.ConnectionAsync(cancellationToken), transaction);
                command.Parameters.Add(new NpgsqlParameter("slug", pointer.Slug));
                command.Parameters.Add(new NpgsqlParameter("article_id", pointer.ArticleId));
                command.Parameters.Add(new NpgsqlParameter("stream_id", pointer.StreamId));
                await command.ExecuteNonQueryAsync(cancellationToken);
                return Result.Ok();
            }
            catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                await write.RollbackAsync();
                return Result.Fail(ResultErrorKind.Conflict, "news.slug.taken");
            }
        }
    }
}