using Contact.Application.Ports;
using Contact.Domain;

namespace Contact.Infrastructure.Memory
{
    public sealed class MemoryInquiryStore : IStudentInquiryRepository, IRecruiterInquiryRepository
    {
        public List<StudentInquiry> Students { get; } = [];

        public List<RecruiterInquiry> Recruiters { get; } = [];

        public Task AddAsync(StudentInquiry inquiry, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Students.Add(inquiry);
            return Task.CompletedTask;
        }

        public Task AddAsync(RecruiterInquiry inquiry, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Recruiters.Add(inquiry);
            return Task.CompletedTask;
        }
    }
}