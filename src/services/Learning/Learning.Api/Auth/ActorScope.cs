using Learning.Application.Ports;
using Learning.Application.ReadModels;

namespace Learning.Api.Auth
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