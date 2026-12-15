using Npgsql;

namespace Contact.Infrastructure.Read
{
    public static class ContactInbox
    {
        private const string InsertSql =
            """
            INSERT INTO inbox_messages (consumer, message_id)
            VALUES (@consumer, @message_id)
            """;

        public static async Task<bool> RememberAsync(
            string connectionString,
            string consumer,
            Guid messageId,
            CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync(cancellationToken);
            if (!await TryRegisterAsync(connection, transaction, consumer, messageId, cancellationToken))
            {
                await transaction.RollbackAsync(cancellationToken);
                return false;
            }

            await transaction.CommitAsync(cancellationToken);
            return true;
        }

        public static async Task<bool> TryRegisterAsync(
            NpgsqlConnection connection,
            NpgsqlTransaction transaction,
            string consumer,
            Guid messageId,
            CancellationToken cancellationToken)
        {
            try
            {
                await using var command = new NpgsqlCommand(InsertSql, connection, transaction);
                command.Parameters.Add(new NpgsqlParameter("consumer", consumer));
                command.Parameters.Add(new NpgsqlParameter("message_id", messageId));
                await command.ExecuteNonQueryAsync(cancellationToken);
                return true;
            }
            catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                return false;
            }
        }
    }
}
