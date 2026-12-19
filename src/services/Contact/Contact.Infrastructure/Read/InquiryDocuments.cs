using System.Text.Json;

using Contact.Contracts;

using JJDevHub.Shared.Kernel;

using Npgsql;

using NpgsqlTypes;

namespace Contact.Infrastructure.Read
{
    public static class InquiryDocuments
    {
        private const string StudentSql =
            """
            INSERT INTO student_inquiry_document (inquiry_id, student_id, email, topic, message, occurred_at)
            VALUES (@inquiry_id, @student_id, @email, @topic, @message, @occurred_at)
            ON CONFLICT (inquiry_id) DO UPDATE
            SET student_id = EXCLUDED.student_id,
                email = EXCLUDED.email,
                topic = EXCLUDED.topic,
                message = EXCLUDED.message,
                occurred_at = EXCLUDED.occurred_at
            """;

        private const string RecruiterSql =
            """
            INSERT INTO recruiter_inquiry_document (inquiry_id, name, email, message, occurred_at)
            VALUES (@inquiry_id, @name, @email, @message, @occurred_at)
            ON CONFLICT (inquiry_id) DO UPDATE
            SET name = EXCLUDED.name,
                email = EXCLUDED.email,
                message = EXCLUDED.message,
                occurred_at = EXCLUDED.occurred_at
            """;

        public static bool IsKnown(string type)
        {
            return type == EventName.For<StudentInquiryReceivedV1>()
                || type == EventName.For<RecruiterInquiryReceivedV1>();
        }

        public static async Task<bool> SaveAsync(
            string connectionString,
            InquiryDelivery delivery,
            CancellationToken cancellationToken)
        {
            if (delivery.Type == EventName.For<StudentInquiryReceivedV1>())
            {
                if (!TryStudent(delivery.Payload, out StudentInquiryReceivedV1? student) || student is null)
                {
                    return false;
                }

                return await StoreAsync(
                    connectionString,
                    delivery.MessageId,
                    (connection, transaction, token) => WriteStudentAsync(connection, transaction, student, token),
                    cancellationToken);
            }

            if (delivery.Type == EventName.For<RecruiterInquiryReceivedV1>())
            {
                if (!TryRecruiter(delivery.Payload, out RecruiterInquiryReceivedV1? recruiter) || recruiter is null)
                {
                    return false;
                }

                return await StoreAsync(
                    connectionString,
                    delivery.MessageId,
                    (connection, transaction, token) => WriteRecruiterAsync(connection, transaction, recruiter, token),
                    cancellationToken);
            }

            return false;
        }

        private static async Task<bool> StoreAsync(
            string connectionString,
            Guid messageId,
            Func<NpgsqlConnection, NpgsqlTransaction, CancellationToken, Task> write,
            CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync(cancellationToken);
            if (!await ContactInbox.TryRegisterAsync(connection, transaction, ContactReadSchema.ProjectorConsumer, messageId, cancellationToken))
            {
                await transaction.RollbackAsync(cancellationToken);
                return true;
            }

            await write(connection, transaction, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        }

        private static async Task WriteStudentAsync(
            NpgsqlConnection connection,
            NpgsqlTransaction transaction,
            StudentInquiryReceivedV1 fact,
            CancellationToken cancellationToken)
        {
            await using var command = new NpgsqlCommand(StudentSql, connection, transaction);
            command.Parameters.Add(new NpgsqlParameter("inquiry_id", fact.InquiryId));
            command.Parameters.Add(new NpgsqlParameter("student_id", fact.StudentId));
            command.Parameters.Add(new NpgsqlParameter("email", fact.Email));
            object topic = fact.Topic is null ? DBNull.Value : fact.Topic;
            command.Parameters.Add(new NpgsqlParameter("topic", topic));
            command.Parameters.Add(new NpgsqlParameter("message", fact.Message));
            command.Parameters.Add(new NpgsqlParameter("occurred_at", NpgsqlDbType.TimestampTz) { Value = fact.OccurredAt });
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        private static async Task WriteRecruiterAsync(
            NpgsqlConnection connection,
            NpgsqlTransaction transaction,
            RecruiterInquiryReceivedV1 fact,
            CancellationToken cancellationToken)
        {
            await using var command = new NpgsqlCommand(RecruiterSql, connection, transaction);
            command.Parameters.Add(new NpgsqlParameter("inquiry_id", fact.InquiryId));
            command.Parameters.Add(new NpgsqlParameter("name", fact.Name));
            command.Parameters.Add(new NpgsqlParameter("email", fact.Email));
            command.Parameters.Add(new NpgsqlParameter("message", fact.Message));
            command.Parameters.Add(new NpgsqlParameter("occurred_at", NpgsqlDbType.TimestampTz) { Value = fact.OccurredAt });
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        private static bool TryStudent(string payload, out StudentInquiryReceivedV1? fact)
        {
            fact = null;
            try
            {
                fact = JsonSerializer.Deserialize(payload, ContractJsonContext.Default.StudentInquiryReceivedV1);
            }
            catch (JsonException)
            {
                return false;
            }

            if (fact is null || fact.InquiryId == Guid.Empty || string.IsNullOrWhiteSpace(fact.StudentId) || string.IsNullOrWhiteSpace(fact.Email) || string.IsNullOrWhiteSpace(fact.Message))
            {
                return false;
            }

            return true;
        }

        private static bool TryRecruiter(string payload, out RecruiterInquiryReceivedV1? fact)
        {
            fact = null;
            try
            {
                fact = JsonSerializer.Deserialize(payload, ContractJsonContext.Default.RecruiterInquiryReceivedV1);
            }
            catch (JsonException)
            {
                return false;
            }

            if (fact is null || fact.InquiryId == Guid.Empty || string.IsNullOrWhiteSpace(fact.Name) || string.IsNullOrWhiteSpace(fact.Email) || string.IsNullOrWhiteSpace(fact.Message))
            {
                return false;
            }

            return true;
        }
    }
}