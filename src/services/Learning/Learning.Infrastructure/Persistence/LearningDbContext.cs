using JJDevHub.Audit;

using Learning.Domain;
using Learning.Infrastructure.Persistence.Rows;

using Microsoft.EntityFrameworkCore;

namespace Learning.Infrastructure.Persistence
{
    public sealed class LearningDbContext(DbContextOptions<LearningDbContext> options) : DbContext(options)
    {
        public DbSet<Category> Categories => Set<Category>();

        public DbSet<Technology> Technologies => Set<Technology>();

        public DbSet<Course> Courses => Set<Course>();

        public DbSet<Lesson> Lessons => Set<Lesson>();

        public DbSet<StudentProgress> StudentProgress => Set<StudentProgress>();

        public DbSet<Enrollment> Enrollments => Set<Enrollment>();

        public DbSet<IdempotencyKey> IdempotencyKeys => Set<IdempotencyKey>();

        public DbSet<OutboxRow> OutboxMessages => Set<OutboxRow>();

        public DbSet<InboxRow> InboxMessages => Set<InboxRow>();

        public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            configurationBuilder.Properties<Slug>().HaveConversion<SlugConverter, SlugComparer>();
            configurationBuilder.Properties<LocalizedText>().HaveConversion<LocalizedTextConverter, LocalizedTextComparer>();
            configurationBuilder.Properties<Visibility>().HaveConversion<VisibilityConverter>();
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(LearningDbContext).Assembly);
        }
    }
}