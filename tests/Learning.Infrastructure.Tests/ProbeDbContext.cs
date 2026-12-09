using Microsoft.EntityFrameworkCore;

namespace Learning.Infrastructure.Tests
{
    internal sealed class ProbeDbContext(DbContextOptions<ProbeDbContext> options) : DbContext(options)
    {
        public DbSet<ProbeNode> Nodes => Set<ProbeNode>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ProbeNode>()
                .HasDiscriminator<string>("kind")
                .HasValue<ProbeCourse>("course")
                .HasValue<ProbeArticle>("article");
        }
    }
}