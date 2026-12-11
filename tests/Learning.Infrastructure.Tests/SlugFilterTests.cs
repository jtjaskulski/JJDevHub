using JJDevHub.Shared.Kernel;

using Learning.Application.UseCases.Commands;
using Learning.Application.UseCases.Handlers;
using Learning.Domain;
using Learning.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Shouldly;

namespace Learning.Infrastructure.Tests
{
    public sealed class SlugFilterTests
    {
        [Fact]
        [Trait("Category", "Integration")]
        public async Task Slug_filter_translates_to_sql()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using LearningPostgres.Running postgres = await LearningPostgres.StartAsync(cancellationToken);
            await LearningPostgres.MigrateAsync(postgres.Write, cancellationToken);
            await using ServiceProvider provider = LearningPostgres.Provider(postgres.Write);
            await LearningPostgres.PublishCategoryAsync(provider, cancellationToken);
            await using AsyncServiceScope publish = provider.CreateAsyncScope();
            Result<Guid> published = await publish.ServiceProvider.GetRequiredService<PublishTechnologyHandler>()
                .HandleAsync(new PublishTechnologyCommand("dotnet", "languages", "C#", "C#"), cancellationToken);
            if (!published.IsSuccess)
            {
                throw new InvalidOperationException(published.Error.Code);
            }

            Result<Slug> slug = Slug.Create("dotnet");
            if (!slug.IsSuccess)
            {
                throw new InvalidOperationException(slug.Error.Code);
            }

            await using AsyncServiceScope scope = provider.CreateAsyncScope();
            LearningDbContext context = scope.ServiceProvider.GetRequiredService<LearningDbContext>();
            string sql = context.Technologies.Where(technology => technology.Slug == slug.Value).ToQueryString();

            sql.Contains("slug", StringComparison.OrdinalIgnoreCase).ShouldBeTrue();
        }
    }
}