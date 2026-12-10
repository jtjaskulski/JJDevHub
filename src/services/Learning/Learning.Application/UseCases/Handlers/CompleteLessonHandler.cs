using JJDevHub.Shared.Kernel;

using Learning.Application.Ports;
using Learning.Application.UseCases.Commands;
using Learning.Domain;

namespace Learning.Application.UseCases.Handlers
{
    public sealed class CompleteLessonHandler(
        IStudentProgressStore progress,
        ILessonRepository lessons,
        IUnitOfWork unitOfWork,
        TimeProvider clock,
        ICurrentActor actor)
    {
        public async Task<Result<LessonCompletion>> HandleAsync(CompleteLessonCommand command, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(actor.Name))
            {
                return Result<LessonCompletion>.Fail(ResultErrorKind.Invalid, "learning.student.missing");
            }

            if (!actor.IsStudent)
            {
                return Result<LessonCompletion>.Fail(ResultErrorKind.Forbidden, "learning.student.required");
            }

            string studentId = actor.Name;
            Lesson? lesson = await lessons.GetBySlugAsync(command.LessonSlug, cancellationToken);
            if (lesson is null)
            {
                return Result<LessonCompletion>.Fail(ResultErrorKind.NotFound, "learning.lesson.missing");
            }

            StudentProgress? existing = await progress.GetAsync(studentId, lesson.Slug.Value, cancellationToken);
            if (existing is not null)
            {
                return await ReplayAsync(existing, cancellationToken);
            }

            StudentProgress created = StudentProgress.Complete(
                studentId,
                lesson.Slug,
                Microseconds(clock.GetUtcNow()));
            await progress.AddAsync(created, cancellationToken);
            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (UniqueProgressException)
            {
                return await ReadWinnerAsync(studentId, lesson.Slug.Value, cancellationToken);
            }

            return Result<LessonCompletion>.Ok(new LessonCompletion(created.CompletedAt, true));
        }

        private static DateTimeOffset Microseconds(DateTimeOffset value)
        {
            long ticks = value.UtcTicks;
            long trimmed = ticks - (ticks % 10);
            return new DateTimeOffset(trimmed, TimeSpan.Zero);
        }

        private async Task<Result<LessonCompletion>> ReplayAsync(StudentProgress existing, CancellationToken cancellationToken)
        {
            _ = existing.Complete(clock.GetUtcNow());
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<LessonCompletion>.Ok(new LessonCompletion(existing.CompletedAt, false));
        }

        private async Task<Result<LessonCompletion>> ReadWinnerAsync(
            string studentId,
            string lessonSlug,
            CancellationToken cancellationToken)
        {
            StudentProgress? winner = await progress.GetAsync(studentId, lessonSlug, cancellationToken);
            if (winner is null)
            {
                return Result<LessonCompletion>.Fail(ResultErrorKind.NotFound, "learning.lesson.missing");
            }

            return Result<LessonCompletion>.Ok(new LessonCompletion(winner.CompletedAt, false));
        }
    }
}