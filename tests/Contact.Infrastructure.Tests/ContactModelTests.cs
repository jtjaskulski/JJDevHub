using Contact.Application;
using Contact.Domain;
using Contact.Infrastructure.Adapters;
using Contact.Infrastructure.Persistence;
using Contact.Infrastructure.Persistence.Rows;

using EFCore.NamingConventions;

using JJDevHub.Shared.Kernel;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Time.Testing;

using Shouldly;

namespace Contact.Infrastructure.Tests
{
    public sealed class ContactModelTests
    {
        [Fact]
        public void Model_maps_two_inquiry_tables_and_outbox()
        {
            using ContactDbContext context = Context();

            IEntityType? students = context.Model.FindEntityType(typeof(StudentInquiry));
            IEntityType? recruiters = context.Model.FindEntityType(typeof(RecruiterInquiry));
            IEntityType? outbox = context.Model.FindEntityType(typeof(OutboxRow));
            students.ShouldNotBeNull();
            recruiters.ShouldNotBeNull();
            outbox.ShouldNotBeNull();
            students.GetTableName().ShouldBe("student_inquiries");
            recruiters.GetTableName().ShouldBe("recruiter_inquiries");
            outbox.GetTableName().ShouldBe("outbox_messages");
            students.GetSchema().ShouldBeNull();
        }

        [Fact]
        public void Model_maps_device_tokens_and_push_delivery()
        {
            using ContactDbContext context = Context();

            IEntityType? devices = context.Model.FindEntityType(typeof(DeviceTokenRow));
            IEntityType? delivery = context.Model.FindEntityType(typeof(PushDeliveryRow));
            devices.ShouldNotBeNull();
            delivery.ShouldNotBeNull();
            devices.GetTableName().ShouldBe("device_tokens");
            delivery.GetTableName().ShouldBe("push_delivery");
            IKey? key = delivery.FindPrimaryKey();
            key.ShouldNotBeNull();
            key.Properties.Single().Name.ShouldBe(nameof(PushDeliveryRow.MessageId));
        }

        [Fact]
        public async Task Add_tracks_inquiry_and_outbox_before_save()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using ContactDbContext context = Context();
            var clock = new FakeTimeProvider();
            clock.SetUtcNow(new DateTimeOffset(2026, 12, 15, 12, 0, 0, TimeSpan.Zero));
            Result<StudentInquiry> created = StudentInquiry.Receive("student-1", "student@example.com", null, "Treść", clock);
            created.IsSuccess.ShouldBeTrue();
            var repository = new EfInquiryRepository(context);
            var outbox = new EfOutbox(context);

            await repository.AddAsync(created.Value, cancellationToken);
            await outbox.EnqueueAsync(InquiryFacts.Student(created.Value, "corr"), cancellationToken);

            context.ChangeTracker.Entries<StudentInquiry>().Count().ShouldBe(1);
            context.ChangeTracker.Entries<OutboxRow>().Count().ShouldBe(1);
        }

        private static ContactDbContext Context()
        {
            var options = new DbContextOptionsBuilder<ContactDbContext>()
                .UseNpgsql("Host=localhost;Database=contact_write;Username=contact_write_owner")
                .UseSnakeCaseNamingConvention()
                .Options;
            return new ContactDbContext(options);
        }
    }
}