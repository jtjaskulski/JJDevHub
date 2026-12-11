using Cv.Application;
using Cv.Application.Ports;

using JJDevHub.Shared.Kernel;

using Npgsql;

namespace Cv.Infrastructure.Persistence
{
    public sealed class NpgsqlSectionIndex(CvWrite write) : ISectionIndex
    {
        private const string FindSql =
            """
            SELECT kind, stream_id
            FROM section_streams
            WHERE section_id = @section_id
            """;

        private const string FindProfileSql =
            """
            SELECT section_id, stream_id
            FROM section_streams
            WHERE kind = 'profile'
            """;

        private const string InsertSql =
            """
            INSERT INTO section_streams (section_id, kind, stream_id)
            VALUES (@section_id, @kind, @stream_id)
            """;

        public async Task<SectionPointer?> FindAsync(Guid id, CancellationToken cancellationToken)
        {
            NpgsqlConnection connection = await write.ConnectionAsync(cancellationToken);
            await using var command = new NpgsqlCommand(FindSql, connection, write.Transaction);
            command.Parameters.Add(new NpgsqlParameter("section_id", id));
            await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return new SectionPointer(reader.GetString(0), id, reader.GetString(1));
        }

        public async Task<SectionPointer?> FindProfileAsync(CancellationToken cancellationToken)
        {
            NpgsqlConnection connection = await write.ConnectionAsync(cancellationToken);
            await using var command = new NpgsqlCommand(FindProfileSql, connection, write.Transaction);
            await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            Guid id = reader.GetGuid(0);
            return new SectionPointer(SectionKinds.Profile, id, reader.GetString(1));
        }

        public async Task<Result> InsertAsync(SectionPointer pointer, CancellationToken cancellationToken)
        {
            NpgsqlTransaction transaction = await write.TransactionAsync(cancellationToken);
            try
            {
                await using var command = new NpgsqlCommand(InsertSql, await write.ConnectionAsync(cancellationToken), transaction);
                command.Parameters.Add(new NpgsqlParameter("section_id", pointer.Id));
                command.Parameters.Add(new NpgsqlParameter("kind", pointer.Kind));
                command.Parameters.Add(new NpgsqlParameter("stream_id", pointer.StreamId));
                await command.ExecuteNonQueryAsync(cancellationToken);
                return Result.Ok();
            }
            catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                await write.RollbackAsync();
                if (pointer.Kind == SectionKinds.Profile)
                {
                    return Result.Fail(ResultErrorKind.Conflict, "cv.profile.exists");
                }

                return Result.Fail(ResultErrorKind.Conflict, "cv.section.conflict");
            }
        }
    }
}