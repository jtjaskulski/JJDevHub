using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

using Shouldly;

namespace Learning.Infrastructure.Tests
{
    public sealed class TphProbeTests
    {
        [Fact]
        public async Task Tph_probe_filters_by_discriminator()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync(cancellationToken);
            var options = new DbContextOptionsBuilder<ProbeDbContext>().UseSqlite(connection).Options;
            await using (var write = new ProbeDbContext(options))
            {
                await write.Database.EnsureCreatedAsync(cancellationToken);
                write.Add(new ProbeCourse
                {
                    Id = Guid.CreateVersion7(),
                    Name = "Kurs",
                    Slug = "basics",
                });
                write.Add(new ProbeArticle
                {
                    Id = Guid.CreateVersion7(),
                    Name = "Notatka",
                    Body = "tresc",
                });
                await write.SaveChangesAsync(cancellationToken);
            }

            await using var read = new ProbeDbContext(options);
            int nodes = await read.Set<ProbeNode>().CountAsync(cancellationToken);
            int courses = await read.Set<ProbeCourse>().CountAsync(cancellationToken);

            nodes.ShouldBe(2);
            courses.ShouldBe(1);
        }
    }
}