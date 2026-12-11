using Learning.Domain;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Learning.Infrastructure.Persistence.Configurations
{
    public sealed class LessonConfiguration : IEntityTypeConfiguration<Lesson>
    {
        public void Configure(EntityTypeBuilder<Lesson> builder)
        {
            PublishedEntryMapping.Map(builder, "lessons");
            builder.Property(lesson => lesson.Visibility);
            builder.Property(lesson => lesson.Order);
            builder.Property(lesson => lesson.Body).HasColumnType("jsonb");
            builder.Property(lesson => lesson.CourseSlug).HasMaxLength(64);
            builder.HasIndex(lesson => new { lesson.CourseSlug, lesson.Order })
                .IsUnique()
                .HasDatabaseName("ix_lessons_course_slug_order");
            builder.HasOne<Course>()
                .WithMany()
                .HasForeignKey(lesson => lesson.CourseSlug)
                .HasPrincipalKey(course => course.Slug);
        }
    }
}