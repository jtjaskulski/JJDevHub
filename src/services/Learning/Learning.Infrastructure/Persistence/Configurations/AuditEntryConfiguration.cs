using JJDevHub.Audit;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Learning.Infrastructure.Persistence.Configurations
{
    public sealed class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
    {
        public void Configure(EntityTypeBuilder<AuditEntry> builder)
        {
            builder.ToTable("audit_entries");
            builder.HasKey(entry => entry.Id);
            builder.Property(entry => entry.Id).UseIdentityAlwaysColumn();
            builder.Property(entry => entry.Actor).HasMaxLength(200).IsRequired();
            builder.Property(entry => entry.Action).HasMaxLength(64).IsRequired();
            builder.Property(entry => entry.EntityType).HasMaxLength(64).IsRequired();
            builder.Property(entry => entry.CorrelationId).HasMaxLength(64).IsRequired();
            builder.Property(entry => entry.PreviousHash).HasMaxLength(64).IsRequired();
            builder.Property(entry => entry.Hash).HasMaxLength(64).IsRequired();
            builder.Property(entry => entry.Before).HasColumnType("text");
            builder.Property(entry => entry.After).HasColumnType("text");
            builder.HasIndex(entry => new { entry.EntityType, entry.EntityId, entry.Id })
                .HasDatabaseName("ix_audit_entries_entity");
        }
    }
}