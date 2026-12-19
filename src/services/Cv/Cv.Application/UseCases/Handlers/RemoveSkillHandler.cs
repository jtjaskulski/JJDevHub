using Cv.Application;
using Cv.Application.Ports;
using Cv.Application.UseCases.Commands;
using Cv.Domain;

using JJDevHub.Shared.Kernel;

namespace Cv.Application.UseCases.Handlers
{
    public sealed class RemoveSkillHandler(
        SectionRecorder recorder,
        TimeProvider clock,
        ICurrentActor actor)
    {
        public async Task<Result<SectionWrite>> HandleAsync(RemoveSkillCommand command, CancellationToken cancellationToken)
        {
            Result known = SectionActor.Require(actor);
            if (!known.IsSuccess)
            {
                return Result<SectionWrite>.Fail(known.Error);
            }

            Result<AggregateRoot> loaded = await recorder.LoadAsync(SectionKinds.Skill, command.Id, cancellationToken);
            if (!loaded.IsSuccess)
            {
                return Result<SectionWrite>.Fail(loaded.Error);
            }

            if (loaded.Value is not Skill skill)
            {
                return Result<SectionWrite>.Fail(ResultErrorKind.NotFound, "cv.section.missing");
            }

            if (skill.Version != command.ExpectedVersion)
            {
                return Result<SectionWrite>.Fail(ResultErrorKind.Conflict, "stream.version.conflict");
            }

            string before = SectionDocuments.Describe(skill);
            Result removed = skill.Remove(clock);
            if (!removed.IsSuccess)
            {
                return Result<SectionWrite>.Fail(removed.Error);
            }

            Result<int> committed = await recorder.CommitAsync(
                skill,
                SectionKinds.Skill,
                actor.Name,
                "skill.removed",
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