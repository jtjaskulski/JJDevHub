using Identity.Domain;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Identity.Infrastructure.Persistence.Configurations
{
    public sealed class InviteConfiguration : IEntityTypeConfiguration<Invite>
    {
        public void Configure(EntityTypeBuilder<Invite> builder)
        {
            builder.ToTable("invites");
            builder.HasKey(invite => invite.Id);
            builder.Property(invite => invite.Id).ValueGeneratedNever();
            builder.Property(invite => invite.Code).HasMaxLength(256).IsRequired();
            builder.HasIndex(invite => invite.Code).IsUnique().HasDatabaseName("ix_invites_code");
            builder.Property(invite => invite.Role).HasMaxLength(16).IsRequired();
            builder.Property(invite => invite.ExpiresAt);
            builder.Property(invite => invite.ConsumedAt);
            builder.Property(invite => invite.Version).IsConcurrencyToken();
        }
    }
}