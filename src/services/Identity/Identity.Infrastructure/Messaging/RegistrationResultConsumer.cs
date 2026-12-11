using System.Text.Json;

using Confluent.Kafka;

using Identity.Application.Ports;
using Identity.Application.UseCases.Commands;
using Identity.Application.UseCases.Handlers;
using Identity.Contracts;

using JJDevHub.Shared.Kernel;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Identity.Infrastructure.Messaging
{
    public sealed class RegistrationResultConsumer(
        IServiceScopeFactory scopes,
        IConsumer<string, string> consumer,
        ILogger<RegistrationResultConsumer> logger) : BackgroundService
    {
        private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(200);

        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        private bool _listening;

        public void Listen()
        {
            if (_listening)
            {
                return;
            }

            consumer.Subscribe(KafkaTopics.Enrollment);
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
            if (!TryRead(result, out Guid messageId, out EnrollmentNotice? notice, out bool accepted) || notice is null)
            {
                logger.LogWarning("Wiadomość zapisu pominięta.");
                Commit(result);
                return;
            }

            await using AsyncServiceScope scope = scopes.CreateAsyncScope();
            CompleteRegistrationHandler handler = scope.ServiceProvider.GetRequiredService<CompleteRegistrationHandler>();
            Result applied = await handler.HandleAsync(
                new CompleteRegistrationCommand(messageId, notice.RegistrationId, accepted),
                cancellationToken);
            if (!applied.IsSuccess)
            {
                logger.LogWarning("Wiadomość zapisu {RegistrationId} skończyła się {Code}.", notice.RegistrationId, applied.Error.Code);
            }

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
                    logger.LogError(exception, "Konsument zapisu powtarza wiadomość.");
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
                logger.LogError(exception, "Odczyt wyniku zapisu nie doszedł.");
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

        private static bool TryRead(
            ConsumeResult<string, string> result,
            out Guid messageId,
            out EnrollmentNotice? notice,
            out bool accepted)
        {
            messageId = Guid.Empty;
            notice = null;
            accepted = false;
            string? idText = KafkaHeaderExtensions.Read(result.Message?.Headers, MessageHeaders.MessageId);
            string? type = KafkaHeaderExtensions.Read(result.Message?.Headers, MessageHeaders.MessageType);
            if (!Guid.TryParse(idText, out messageId) || messageId == Guid.Empty)
            {
                return false;
            }

            if (type == EnrollmentMessages.Confirmed)
            {
                accepted = true;
            }
            else if (type == EnrollmentMessages.Rejected)
            {
                accepted = false;
            }
            else
            {
                return false;
            }

            string payload = result.Message?.Value ?? "";
            EnrollmentNotice? parsed = JsonSerializer.Deserialize<EnrollmentNotice>(payload, Json);
            if (parsed is null || parsed.RegistrationId == Guid.Empty)
            {
                return false;
            }

            notice = parsed;
            return true;
        }
    }
}
