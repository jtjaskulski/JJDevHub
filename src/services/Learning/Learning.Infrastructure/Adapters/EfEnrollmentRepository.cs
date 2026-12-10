using Learning.Application.Ports;
using Learning.Domain;
using Learning.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Learning.Infrastructure.Adapters
{
    public sealed class EfEnrollmentRepository(LearningDbContext context) : IEnrollmentRepository
    {
        public Task AddAsync(Enrollment enrollment, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            context.Enrollments.Add(enrollment);
            return Task.CompletedTask;
        }

        public Task<Enrollment?> FindBySubjectAsync(string subject, CancellationToken cancellationToken)
        {
            return context.Enrollments.FirstOrDefaultAsync(enrollment => enrollment.Subject == subject, cancellationToken);
        }
    }
}
