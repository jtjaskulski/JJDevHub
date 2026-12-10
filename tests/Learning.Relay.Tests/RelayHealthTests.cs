using Learning.Infrastructure.Health;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

using Shouldly;

namespace Learning.Relay.Tests
{
    public sealed class RelayHealthTests
    {
        [Fact]
        public void Relay_checks_write_and_kafka_without_live_tag()
        {
            var services = new ServiceCollection();
            LearningHealthChecks.AddSelf(services);
            LearningHealthChecks.AddWrite(services, "Host=127.0.0.1;Port=1;Database=learning_write;Username=learning;Password=learning");
            LearningHealthChecks.AddKafka(services, "127.0.0.1:1");
            using ServiceProvider provider = services.BuildServiceProvider();
            HealthCheckServiceOptions options = provider.GetRequiredService<IOptions<HealthCheckServiceOptions>>().Value;

            string[] names = Names(options);
            names.ShouldBe([LearningHealthChecks.KafkaName, LearningHealthChecks.WriteName, LearningHealthChecks.SelfName]);
            HealthCheckRegistration self = One(options, LearningHealthChecks.SelfName);
            self.Tags.ShouldContain(LearningHealthChecks.LiveTag);
            self.Tags.ShouldNotContain(LearningHealthChecks.ReadyTag);
            HealthCheckRegistration write = One(options, LearningHealthChecks.WriteName);
            write.Tags.ShouldContain(LearningHealthChecks.ReadyTag);
            write.Tags.ShouldNotContain(LearningHealthChecks.LiveTag);
            write.Timeout.ShouldBe(LearningHealthChecks.CheckTimeout);
            HealthCheckRegistration kafka = One(options, LearningHealthChecks.KafkaName);
            kafka.Tags.ShouldContain(LearningHealthChecks.ReadyTag);
            kafka.Tags.ShouldNotContain(LearningHealthChecks.LiveTag);
            kafka.Timeout.ShouldBe(LearningHealthChecks.CheckTimeout);
        }

        private static string[] Names(HealthCheckServiceOptions options)
        {
            return options.Registrations
                .Select(registration => registration.Name)
                .Order(StringComparer.Ordinal)
                .ToArray();
        }

        private static HealthCheckRegistration One(HealthCheckServiceOptions options, string name)
        {
            HealthCheckRegistration? found = null;
            foreach (HealthCheckRegistration registration in options.Registrations)
            {
                if (registration.Name == name)
                {
                    found = registration;
                    break;
                }
            }

            if (found is null)
            {
                throw new InvalidOperationException($"Brak checka {name}.");
            }

            return found;
        }
    }
}