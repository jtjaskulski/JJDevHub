using Identity.Domain;
using Identity.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Identity.Infrastructure.Persistence.Configurations
{
    public sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
    {
        public void Configure(EntityTypeBuilder<Account> builder)
        {
            builder.ToTable("accounts");
            builder.HasKey(account => account.Id);
            builder.Property(account => account.Id).ValueGeneratedNever();
            builder.Property(account => account.Email).HasMaxLength(320).IsRequired();
            builder.HasIndex(account => account.Email)
                .IsUnique()
                .HasDatabaseName(IdentityConstraints.Email);
            builder.Property(account => account.PasswordHash).IsRequired();
            builder.Property(account => account.Role).HasMaxLength(16).IsRequired();
            builder.HasIndex(account => account.Role)
                .IsUnique()
                .HasFilter("\"role\" = 'owner'")
                .HasDatabaseName(IdentityConstraints.OneOwner);
            builder.Property(account => account.CreatedAt);
            builder.Property(account => account.IsActive);
            builder.Property(account => account.Version).IsConcurrencyToken();
        }
    }
}