using JJDevHub.Shared.Kernel;

using Learning.Domain;
using Learning.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Shouldly;

namespace Learning.Infrastructure.Tests
{
    public sealed class ComparerTests
    {
        [Fact]
        [Trait("Category", "Integration")]
        public async Task Slug_comparer_leaves_entity_unchanged_after_read()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using LearningPostgres.Running postgres = await LearningPostgres.StartAsync(cancellationToken);
            await LearningPostgres.MigrateAsync(postgres.Write, cancellationToken);
            await using ServiceProvider provider = LearningPostgres.Provider(postgres.Write);
            await LearningPostgres.PublishLessonAsync(provider, cancellationToken);

            await using AsyncServiceScope scope = provider.CreateAsyncScope();
            LearningDbContext context = scope.ServiceProvider.GetRequiredService<LearningDbContext>();
            Technology technology = await context.Technologies.SingleAsync(cancellationToken);
            context.ChangeTracker.DetectChanges();

            context.Entry(technology).State.ShouldBe(EntityState.Unchanged);
            int version = technology.Version;
            await context.SaveChangesAsync(cancellationToken);
            technology.Version.ShouldBe(version);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Localized_text_same_content_stays_unchanged()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using LearningPostgres.Running postgres = await LearningPostgres.StartAsync(cancellationToken);
            await LearningPostgres.MigrateAsync(postgres.Write, cancellationToken);
            await using ServiceProvider provider = LearningPostgres.Provider(postgres.Write);
            await LearningPostgres.PublishLessonAsync(provider, cancellationToken);

            await using AsyncServiceScope scope = provider.CreateAsyncScope();
            LearningDbContext context = scope.ServiceProvider.GetRequiredService<LearningDbContext>();
            Technology technology = await context.Technologies.SingleAsync(cancellationToken);
            LocalizedText same = LocalizedText.Restore(technology.Name.Polish, technology.Name.English);
            Result renamed = technology.ChangeName(same);
            if (!renamed.IsSuccess)
            {
                throw new InvalidOperationException(renamed.Error.Code);
            }

            context.ChangeTracker.DetectChanges();

            context.Entry(technology).State.ShouldBe(EntityState.Unchanged);
        }
    }
}