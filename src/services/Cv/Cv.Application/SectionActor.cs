using Cv.Application.Ports;

using JJDevHub.Audit;
using JJDevHub.Shared.Kernel;

namespace Cv.Application
{
    public static class SectionActor
    {
        public static Result Require(ICurrentActor actor)
        {
            if (!actor.IsOwner)
            {
                return Result.Fail(ResultErrorKind.Forbidden, "cv.owner.required");
            }

            return AuditActors.Require(actor.Name, "cv.actor.missing");
        }
    }
}