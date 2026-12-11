using JJDevHub.Shared.Kernel;

namespace Learning.Domain
{
    public sealed class Enrollment : Entity
    {
        private Enrollment(Guid id, string subject, DateTimeOffset enrolledAt)
            : base(id)
        {
            Subject = subject;
            EnrolledAt = enrolledAt;
        }

        private Enrollment()
            : base(Guid.Empty)
        {
            Subject = "";
        }

        public string Subject { get; }

        public DateTimeOffset EnrolledAt { get; }

        public static Result<Enrollment> Create(string subject, TimeProvider clock)
        {
            if (string.IsNullOrWhiteSpace(subject))
            {
                return Result<Enrollment>.Fail(ResultErrorKind.Invalid, "learning.subject.blank");
            }

            var enrollment = new Enrollment(Guid.CreateVersion7(), subject.Trim(), clock.GetUtcNow());
            return Result<Enrollment>.Ok(enrollment);
        }
    }
}
