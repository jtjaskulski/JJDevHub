using Cv.Application;
using Cv.Application.Ports;
using Cv.Application.UseCases.Commands;
using Cv.Domain;

using JJDevHub.Shared.Kernel;

namespace Cv.Application.UseCases.Handlers
{
    public sealed class ReviseSectionHandler(
        SectionRecorder recorder,
        TimeProvider clock,
        ICurrentActor actor)
    {
        public async Task<Result<SectionWrite>> HandleAsync(ReviseSectionCommand command, CancellationToken cancellationToken)
        {
            Result known = SectionActor.Require(actor);
            if (!known.IsSuccess)
            {
                return Result<SectionWrite>.Fail(known.Error);
            }

            Result<AggregateRoot> loaded = await recorder.LoadAsync(command.Kind, command.Id, cancellationToken);
            if (!loaded.IsSuccess)
            {
                return Result<SectionWrite>.Fail(loaded.Error);
            }

            AggregateRoot section = loaded.Value;
            if (section.Version != command.ExpectedVersion)
            {
                return Result<SectionWrite>.Fail(ResultErrorKind.Conflict, "stream.version.conflict");
            }

            string before = SectionDocuments.Describe(section);
            Result revised = SectionInput.Revise(section, command, clock);
            if (!revised.IsSuccess)
            {
                return Result<SectionWrite>.Fail(revised.Error);
            }

            Result<int> committed = await recorder.CommitAsync(
                section,
                command.Kind,
                actor.Name,
                command.Kind + ".revised",
                before,
                cancellationToken);
            if (!committed.IsSuccess)
            {
                return Result<SectionWrite>.Fail(committed.Error);
            }

            return Result<SectionWrite>.Ok(new SectionWrite(command.Id, committed.Value));
        }
    }
}