using Learning.Domain;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Learning.Infrastructure.Persistence.Configurations
{
    public sealed class EnrollmentConfiguration : IEntityTypeConfiguration<Enrollment>
    {
        public const string SubjectIndex = "ix_enrollments_subject";

        public void Configure(EntityTypeBuilder<Enrollment> builder)
        {
            builder.ToTable("enrollments");
            builder.HasKey(enrollment => enrollment.Id);
            builder.Property(enrollment => enrollment.Id).ValueGeneratedNever();
            builder.Property(enrollment => enrollment.Subject).HasMaxLength(64).IsRequired();
            builder.HasIndex(enrollment => enrollment.Subject)
                .IsUnique()
                .HasDatabaseName(SubjectIndex);
            builder.Property(enrollment => enrollment.EnrolledAt);
        }
    }
}
