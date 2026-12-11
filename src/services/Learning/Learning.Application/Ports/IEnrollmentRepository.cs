using Learning.Domain;

namespace Learning.Application.Ports
{
    public interface IEnrollmentRepository
    {
        Task AddAsync(Enrollment enrollment, CancellationToken cancellationToken);

        Task<Enrollment?> FindBySubjectAsync(string subject, CancellationToken cancellationToken);
    }
}
