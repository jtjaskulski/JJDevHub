using News.Application.Ports;
using News.Application.ReadModels;

namespace News.Api.Auth
{
    public static class ActorScope
    {
        public static VisibilityScope Of(ICurrentActor actor)
        {
            if (actor.IsOwner)
            {
                return VisibilityScope.All;
            }

            if (actor.IsStudent)
            {
                return VisibilityScope.Students;
            }

            return VisibilityScope.Public;
        }
    }
}