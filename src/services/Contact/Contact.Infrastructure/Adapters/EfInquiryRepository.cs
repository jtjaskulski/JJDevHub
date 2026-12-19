using Contact.Application.Ports;
using Contact.Domain;
using Contact.Infrastructure.Persistence;

namespace Contact.Infrastructure.Adapters
{
    public sealed class EfInquiryRepository(ContactDbContext context) : IStudentInquiryRepository, IRecruiterInquiryRepository
    {
        public Task AddAsync(StudentInquiry inquiry, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            context.StudentInquiries.Add(inquiry);
            return Task.CompletedTask;
        }

        public Task AddAsync(RecruiterInquiry inquiry, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            context.RecruiterInquiries.Add(inquiry);
            return Task.CompletedTask;
        }
    }
}