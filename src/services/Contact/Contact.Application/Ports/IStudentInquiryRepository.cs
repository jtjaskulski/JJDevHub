using Contact.Domain;

namespace Contact.Application.Ports
{
    public interface IStudentInquiryRepository
    {
        Task AddAsync(StudentInquiry inquiry, CancellationToken cancellationToken);
    }
}