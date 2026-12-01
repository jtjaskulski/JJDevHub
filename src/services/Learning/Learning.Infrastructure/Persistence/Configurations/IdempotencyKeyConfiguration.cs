using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Learning.Infrastructure.Persistence.Configurations
{
    public sealed class IdempotencyKeyConfiguration : IEntityTypeConfiguration<IdempotencyKey>
    {
        public void Configure(EntityTypeBuilder<IdempotencyKey> builder)
        {
            builder.ToTable("idempotency_keys");
            builder.HasKey(row => row.Id);
            builder.Property(row => row.Id).ValueGeneratedNever();
            builder.Property(row => row.Scope).HasMaxLength(64);
            builder.Property(row => row.Key).HasMaxLength(200);
            builder.Property(row => row.RequestHash).HasMaxLength(64);
            builder.Property(row => row.ResponseBody).HasColumnType("text");
            builder.Property(row => row.ContentType).HasMaxLength(200);
            builder.Property(row => row.Location).HasMaxLength(512);
            builder.HasIndex(row => new { row.Scope, row.Key }).IsUnique();
        }
    }
}