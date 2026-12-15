using Contact.Domain;

namespace Contact.Application.Ports
{
    public interface IRecruiterInquiryRepository
    {
        Task AddAsync(RecruiterInquiry inquiry, CancellationToken cancellationToken);
    }
}