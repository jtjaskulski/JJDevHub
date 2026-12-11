using Learning.Infrastructure.Persistence.Rows;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Learning.Infrastructure.Persistence.Configurations
{
    public sealed class InboxRowConfiguration : IEntityTypeConfiguration<InboxRow>
    {
        public void Configure(EntityTypeBuilder<InboxRow> builder)
        {
            builder.ToTable("inbox_messages");
            builder.HasKey(row => new { row.Consumer, row.MessageId });
            builder.Property(row => row.Consumer).HasMaxLength(64);
            builder.Property(row => row.MessageId).ValueGeneratedNever();
        }
    }
}
