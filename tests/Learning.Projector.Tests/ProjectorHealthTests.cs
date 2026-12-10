using Learning.Infrastructure.Health;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

using Shouldly;

namespace Learning.Projector.Tests
{
    public sealed class ProjectorHealthTests
    {
        [Fact]
        public void Projector_checks_read_and_kafka_without_live_tag()
        {
            var services = new ServiceCollection();
            LearningHealthChecks.AddSelf(services);
            LearningHealthChecks.AddRead(services, "Host=127.0.0.1;Port=1;Database=learning_read;Username=learning;Password=learning");
            LearningHealthChecks.AddKafka(services, "127.0.0.1:1");
            using ServiceProvider provider = services.BuildServiceProvider();
            HealthCheckServiceOptions options = provider.GetRequiredService<IOptions<HealthCheckServiceOptions>>().Value;

            string[] names = options.Registrations
                .Select(registration => registration.Name)
                .Order(StringComparer.Ordinal)
                .ToArray();
            names.ShouldBe([LearningHealthChecks.KafkaName, LearningHealthChecks.ReadName, LearningHealthChecks.SelfName]);
            HealthCheckRegistration self = One(options, LearningHealthChecks.SelfName);
            self.Tags.ShouldContain(LearningHealthChecks.LiveTag);
            self.Tags.ShouldNotContain(LearningHealthChecks.ReadyTag);
            HealthCheckRegistration read = One(options, LearningHealthChecks.ReadName);
            read.Tags.ShouldContain(LearningHealthChecks.ReadyTag);
            read.Tags.ShouldNotContain(LearningHealthChecks.LiveTag);
            read.Timeout.ShouldBe(LearningHealthChecks.CheckTimeout);
            names.ShouldNotContain(LearningHealthChecks.WriteName);
            HealthCheckRegistration kafka = One(options, LearningHealthChecks.KafkaName);
            kafka.Tags.ShouldContain(LearningHealthChecks.ReadyTag);
            kafka.Tags.ShouldNotContain(LearningHealthChecks.LiveTag);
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