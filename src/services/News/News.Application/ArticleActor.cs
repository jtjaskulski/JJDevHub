using JJDevHub.Audit;
using JJDevHub.Shared.Kernel;

using News.Application.Ports;

namespace News.Application
{
    public static class ArticleActor
    {
        public static Result Require(ICurrentActor actor)
        {
            if (!actor.IsOwner)
            {
                return Result.Fail(ResultErrorKind.Forbidden, "news.owner.required");
            }

            return AuditActors.Require(actor.Name, "news.actor.missing");
        }
    }
}