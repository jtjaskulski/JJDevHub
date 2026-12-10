using Identity.Infrastructure.Persistence.Rows;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Identity.Infrastructure.Persistence.Configurations
{
    public sealed class OutboxRowConfiguration : IEntityTypeConfiguration<OutboxRow>
    {
        public void Configure(EntityTypeBuilder<OutboxRow> builder)
        {
            builder.ToTable("outbox_messages");
            builder.HasKey(row => row.Id);
            builder.Property(row => row.Id).UseIdentityAlwaysColumn();
            builder.Property(row => row.MessageId).ValueGeneratedNever();
            builder.Property(row => row.Topic).HasMaxLength(128);
            builder.Property(row => row.Key).HasMaxLength(64);
            builder.Property(row => row.Type).HasMaxLength(128);
            builder.Property(row => row.Payload).HasColumnType("jsonb");
            builder.Property(row => row.Attempts).HasDefaultValue(0);
            builder.HasIndex(row => row.MessageId)
                .IsUnique()
                .HasDatabaseName("ix_outbox_messages_message_id");
            builder.HasIndex(row => row.Id)
                .HasFilter("published_at IS NULL")
                .HasDatabaseName("ix_outbox_messages_unpublished");
        }
    }
}
