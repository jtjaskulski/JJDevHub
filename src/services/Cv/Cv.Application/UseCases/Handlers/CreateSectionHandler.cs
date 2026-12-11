using Cv.Application;
using Cv.Application.Ports;
using Cv.Application.UseCases.Commands;
using Cv.Domain;

using JJDevHub.Shared.Kernel;

namespace Cv.Application.UseCases.Handlers
{
    public sealed class CreateSectionHandler(
        SectionRecorder recorder,
        TimeProvider clock,
        ICurrentActor actor)
    {
        public async Task<Result<SectionWrite>> HandleAsync(CreateSectionCommand command, CancellationToken cancellationToken)
        {
            Result known = SectionActor.Require(actor);
            if (!known.IsSuccess)
            {
                return Result<SectionWrite>.Fail(known.Error);
            }

            if (command.Kind == SectionKinds.Profile)
            {
                SectionPointer? existing = await recorder.FindProfileAsync(cancellationToken);
                if (existing is not null)
                {
                    return Result<SectionWrite>.Fail(ResultErrorKind.Conflict, "cv.profile.exists");
                }
            }

            Result<AggregateRoot> created = SectionInput.Create(command, clock);
            if (!created.IsSuccess)
            {
                return Result<SectionWrite>.Fail(created.Error);
            }

            var pointer = new SectionPointer(
                command.Kind,
                created.Value.Id,
                SectionKinds.Stream(command.Kind, created.Value.Id));
            Result inserted = await recorder.InsertAsync(pointer, cancellationToken);
            if (!inserted.IsSuccess)
            {
                return Result<SectionWrite>.Fail(inserted.Error);
            }

            Result<int> committed = await recorder.CommitAsync(
                created.Value,
                command.Kind,
                actor.Name,
                command.Kind + ".created",
                null,
                cancellationToken);
            if (!committed.IsSuccess)
            {
                return Result<SectionWrite>.Fail(committed.Error);
            }

            return Result<SectionWrite>.Ok(new SectionWrite(created.Value.Id, committed.Value));
        }
    }
}