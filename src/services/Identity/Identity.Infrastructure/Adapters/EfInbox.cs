using Identity.Application.Ports;
using Identity.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

using Npgsql;

namespace Identity.Infrastructure.Adapters
{
    public sealed class EfInbox(IdentityDbContext context) : IInbox
    {
        private const string InsertSql =
            """
            INSERT INTO inbox_messages (consumer, message_id)
            VALUES (@consumer, @message_id)
            """;

        private const string Savepoint = "inbox";

        public async Task<bool> TryRegisterAsync(string consumer, Guid messageId, CancellationToken cancellationToken)
        {
            IDbContextTransaction? current = context.Database.CurrentTransaction;
            if (current is null)
            {
                throw new InvalidOperationException("Brak transakcji inboxu.");
            }

            var connection = (NpgsqlConnection)context.Database.GetDbConnection();
            if (connection.State != System.Data.ConnectionState.Open)
            {
                await connection.OpenAsync(cancellationToken);
            }

            var transaction = (NpgsqlTransaction)current.GetDbTransaction();
            await current.CreateSavepointAsync(Savepoint, cancellationToken);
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
                await current.RollbackToSavepointAsync(Savepoint, cancellationToken);
                return false;
            }
        }
    }
}
