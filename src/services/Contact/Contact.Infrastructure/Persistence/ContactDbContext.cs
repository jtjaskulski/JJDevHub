using Contact.Application;
using Contact.Domain;
using Contact.Infrastructure.Persistence.Rows;

using Microsoft.EntityFrameworkCore;

namespace Contact.Infrastructure.Persistence
{
    public sealed class ContactDbContext(DbContextOptions<ContactDbContext> options) : DbContext(options)
    {
        public DbSet<StudentInquiry> StudentInquiries => Set<StudentInquiry>();

        public DbSet<RecruiterInquiry> RecruiterInquiries => Set<RecruiterInquiry>();

        public DbSet<OutboxRow> OutboxMessages => Set<OutboxRow>();

        public DbSet<IdempotencyKey> IdempotencyKeys => Set<IdempotencyKey>();

        public DbSet<DeviceTokenRow> DeviceTokens => Set<DeviceTokenRow>();

        public DbSet<PushDeliveryRow> PushDeliveries => Set<PushDeliveryRow>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            MapStudent(modelBuilder);
            MapRecruiter(modelBuilder);
            MapOutbox(modelBuilder);
            MapIdempotency(modelBuilder);
            MapDevices(modelBuilder);
            MapPush(modelBuilder);
        }

        private static void MapStudent(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<StudentInquiry>(row =>
            {
                row.ToTable("student_inquiries");
                row.HasKey(inquiry => inquiry.Id);
                row.Property(inquiry => inquiry.Id).ValueGeneratedNever();
                row.Property(inquiry => inquiry.StudentId).HasMaxLength(200).IsRequired();
                row.Property(inquiry => inquiry.Email).HasMaxLength(InquiryRules.EmailMax).IsRequired();
                row.Property(inquiry => inquiry.Topic).HasMaxLength(InquiryRules.TopicMax);
                row.Property(inquiry => inquiry.Message).HasMaxLength(InquiryRules.MessageMax).IsRequired();
            });
        }

        private static void MapRecruiter(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<RecruiterInquiry>(row =>
            {
                row.ToTable("recruiter_inquiries");
                row.HasKey(inquiry => inquiry.Id);
                row.Property(inquiry => inquiry.Id).ValueGeneratedNever();
                row.Property(inquiry => inquiry.Name).HasMaxLength(InquiryRules.NameMax).IsRequired();
                row.Property(inquiry => inquiry.Email).HasMaxLength(InquiryRules.EmailMax).IsRequired();
                row.Property(inquiry => inquiry.Message).HasMaxLength(InquiryRules.MessageMax).IsRequired();
            });
        }

        private static void MapOutbox(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<OutboxRow>(row =>
            {
                row.ToTable("outbox_messages");
                row.HasKey(item => item.Id);
                row.Property(item => item.Id).UseIdentityAlwaysColumn();
                row.Property(item => item.MessageId).ValueGeneratedNever();
                row.Property(item => item.Topic).HasMaxLength(128).IsRequired();
                row.Property(item => item.Key).HasMaxLength(64).IsRequired();
                row.Property(item => item.Type).HasMaxLength(128).IsRequired();
                row.Property(item => item.Payload).HasColumnType("jsonb").IsRequired();
                row.Property(item => item.Attempts).HasDefaultValue(0);
                row.HasIndex(item => item.MessageId).IsUnique();
                row.HasIndex(item => item.Id).HasFilter("published_at IS NULL");
            });
        }

        private static void MapIdempotency(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<IdempotencyKey>(row =>
            {
                row.ToTable("idempotency_keys");
                row.HasKey(item => item.Id);
                row.Property(item => item.Id).ValueGeneratedNever();
                row.Property(item => item.Scope).HasMaxLength(64).IsRequired();
                row.Property(item => item.Key).HasMaxLength(200).IsRequired();
                row.Property(item => item.RequestHash).HasMaxLength(64).IsRequired();
                row.Property(item => item.ResponseBody).HasColumnType("text").IsRequired();
                row.Property(item => item.ContentType).HasMaxLength(200);
                row.Property(item => item.Location).HasMaxLength(512);
                row.HasIndex(item => new { item.Scope, item.Key }).IsUnique();
            });
        }

        private static void MapDevices(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<DeviceTokenRow>(row =>
            {
                row.ToTable("device_tokens");
                row.HasKey(item => item.Token);
                row.Property(item => item.Token).HasMaxLength(DeviceRules.TokenMax).IsRequired();
                row.Property(item => item.OwnerSub).HasMaxLength(200).IsRequired();
                row.Property(item => item.Platform).HasMaxLength(16).IsRequired();
                row.HasIndex(item => item.OwnerSub);
            });
        }

        private static void MapPush(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<PushDeliveryRow>(row =>
            {
                row.ToTable("push_delivery");
                row.HasKey(item => item.MessageId);
                row.Property(item => item.MessageId).ValueGeneratedNever();
                row.Property(item => item.Channel).HasMaxLength(32).IsRequired();
                row.Property(item => item.Attempts).HasDefaultValue(0);
            });
        }
    }
}