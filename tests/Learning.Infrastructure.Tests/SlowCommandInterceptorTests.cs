using System.Globalization;

using Learning.Infrastructure.Persistence;
using Learning.Infrastructure.Persistence.Interceptors;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Shouldly;

namespace Learning.Infrastructure.Tests
{
    public sealed class SlowCommandInterceptorTests
    {
        [Fact]
        public void Slow_command_logs_past_threshold()
        {
            var logger = new CollectingLogger<SlowCommandInterceptor>();
            var interceptor = new SlowCommandInterceptor(logger);
            TimeSpan below = SlowCommandInterceptor.Threshold - TimeSpan.FromMilliseconds(1);
            TimeSpan above = SlowCommandInterceptor.Threshold + TimeSpan.FromMilliseconds(1);

            interceptor.LogIfSlow(below);
            logger.Messages.Count.ShouldBe(0);

            interceptor.LogIfSlow(above);

            logger.Messages.Count.ShouldBe(1);
            string message = logger.Messages[0];
            message.ShouldContain("ms");
            message.ShouldContain(above.TotalMilliseconds.ToString(CultureInfo.InvariantCulture));
            message.Contains("SELECT", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Slow_command_over_threshold_logs_on_postgres()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using LearningPostgres.Running postgres = await LearningPostgres.StartAsync(cancellationToken);
            await LearningPostgres.MigrateAsync(postgres.Write, cancellationToken);
            var logger = new CollectingLogger<SlowCommandInterceptor>();
            var services = new ServiceCollection();
            services.AddSingleton<ILogger<SlowCommandInterceptor>>(logger);
            services.AddLearningPersistence(postgres.Write);
            await using ServiceProvider provider = services.BuildServiceProvider();
            await using AsyncServiceScope scope = provider.CreateAsyncScope();
            LearningDbContext context = scope.ServiceProvider.GetRequiredService<LearningDbContext>();

            await context.Database.ExecuteSqlRawAsync("SELECT 1", cancellationToken);
            logger.Messages.Count.ShouldBe(0);

            await context.Database.ExecuteSqlRawAsync(
                "SELECT pg_sleep({0})",
                new object[] { 0.35 },
                cancellationToken);

            logger.Messages.Count.ShouldBe(1);
            string message = logger.Messages[0];
            message.ShouldContain("ms");
            message.Contains("SELECT", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
            message.Contains("pg_sleep", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
        }
    }
}