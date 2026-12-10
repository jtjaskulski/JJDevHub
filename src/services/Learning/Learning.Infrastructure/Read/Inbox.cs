using Npgsql;

namespace Learning.Infrastructure.Read
{
    public static class Inbox
    {
        public const string ConsumerName = "learning-projector";

        private const string InsertSql =
            """
            INSERT INTO inbox_messages (consumer, message_id)
            VALUES (@consumer, @message_id)
            """;

        public static async Task<bool> TryRegisterAsync(
            NpgsqlConnection connection,
            NpgsqlTransaction transaction,
            Guid messageId,
            CancellationToken cancellationToken)
        {
            try
            {
                await using var command = new NpgsqlCommand(InsertSql, connection, transaction);
                command.Parameters.Add(new NpgsqlParameter("consumer", ConsumerName));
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