using System.Text.Json;

using Confluent.Kafka;

using Learning.Application.UseCases.Commands;
using Learning.Application.UseCases.Handlers;
using Learning.Contracts;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Learning.Infrastructure.Messaging
{
    public sealed class EnrollmentConsumer(
        IServiceScopeFactory scopes,
        IConsumer<string, string> consumer,
        ILogger<EnrollmentConsumer> logger) : BackgroundService
    {
        public const string GroupName = "learning-enrollment";

        private const string RegistrationTopic = "identity.registration";

        private const string RequestedType = "identity.registration-requested.v1";

        private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(200);

        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        private bool _listening;

        public void Listen()
        {
            if (_listening)
            {
                return;
            }

            consumer.Subscribe(RegistrationTopic);
            _listening = true;
        }

        public async Task<bool> PollOnceAsync(TimeSpan timeout, CancellationToken cancellationToken)
        {
            Listen();
            ConsumeResult<string, string>? result = consumer.Consume(timeout);
            if (result is null)
            {
                return false;
            }

            await HandleOnceAsync(result, cancellationToken);
            return true;
        }

        public async Task HandleOnceAsync(ConsumeResult<string, string> result, CancellationToken cancellationToken)
        {
            if (!TryRead(result, out Guid messageId, out RegistrationRequestedNotice? notice) || notice is null)
            {
                logger.LogWarning("Prośba rejestracji pominięta.");
                Commit(result);
                return;
            }

            await using AsyncServiceScope scope = scopes.CreateAsyncScope();
            EnrollStudentHandler handler = scope.ServiceProvider.GetRequiredService<EnrollStudentHandler>();
            string? correlation = KafkaHeaderExtensions.Read(result.Message?.Headers, MessageHeaders.CorrelationId);
            await handler.HandleAsync(
                new EnrollStudentCommand(messageId, notice.RegistrationId, notice.Subject ?? "", correlation),
                cancellationToken);
            Commit(result);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            Listen();
            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    ConsumeResult<string, string>? result = Read(stoppingToken);
                    if (result is null)
                    {
                        continue;
                    }

                    await RetryAsync(result, stoppingToken);
                }
            }
            finally
            {
                consumer.Close();
            }
        }

        private async Task RetryAsync(ConsumeResult<string, string> result, CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    await HandleOnceAsync(result, cancellationToken);
                    return;
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    logger.LogError(exception, "Konsument zapisu studenta powtarza wiadomość.");
                    await Task.Delay(RetryDelay, cancellationToken);
                }
            }
        }

        private ConsumeResult<string, string>? Read(CancellationToken cancellationToken)
        {
            try
            {
                return consumer.Consume(cancellationToken);
            }
            catch (ConsumeException exception)
            {
                logger.LogError(exception, "Odczyt prośby rejestracji nie doszedł.");
                return null;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return null;
            }
        }

        private void Commit(ConsumeResult<string, string> result)
        {
            consumer.StoreOffset(result);
            consumer.Commit();
        }

        private static bool TryRead(ConsumeResult<string, string> result, out Guid messageId, out RegistrationRequestedNotice? notice)
        {
            messageId = Guid.Empty;
            notice = null;
            string? idText = KafkaHeaderExtensions.Read(result.Message?.Headers, MessageHeaders.MessageId);
            string? type = KafkaHeaderExtensions.Read(result.Message?.Headers, MessageHeaders.MessageType);
            if (!Guid.TryParse(idText, out messageId) || messageId == Guid.Empty || type != RequestedType)
            {
                return false;
            }

            string payload = result.Message?.Value ?? "";
            RegistrationRequestedNotice? parsed = JsonSerializer.Deserialize<RegistrationRequestedNotice>(payload, Json);
            if (parsed is null || parsed.RegistrationId == Guid.Empty)
            {
                return false;
            }

            notice = parsed;
            return true;
        }
    }
}
