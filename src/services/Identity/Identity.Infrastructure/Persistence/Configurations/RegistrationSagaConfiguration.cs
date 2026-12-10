using Identity.Domain;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Identity.Infrastructure.Persistence.Configurations
{
    public sealed class RegistrationSagaConfiguration : IEntityTypeConfiguration<RegistrationSaga>
    {
        public void Configure(EntityTypeBuilder<RegistrationSaga> builder)
        {
            builder.ToTable("registration_sagas");
            builder.HasKey(saga => saga.Id);
            builder.Property(saga => saga.Id).ValueGeneratedNever();
            builder.Property(saga => saga.AccountId).ValueGeneratedNever();
            builder.Property(saga => saga.State).HasConversion<string>().HasMaxLength(32);
            builder.Property(saga => saga.RequestedAt);
            builder.Property(saga => saga.Version).IsConcurrencyToken();
            builder.HasIndex(saga => new { saga.State, saga.RequestedAt })
                .HasDatabaseName("ix_registration_sagas_state_requested_at");
        }
    }
}
