namespace Learning.Application.ReadModels
{
    public static class VisibilityScopeValues
    {
        public static string[] Of(VisibilityScope scope)
        {
            switch (scope)
            {
                case VisibilityScope.Public:
                    return ["public"];
                case VisibilityScope.Students:
                    return ["public", "students"];
                case VisibilityScope.All:
                    return ["public", "students", "private"];
                default:
                    throw new InvalidOperationException("learning.visibility.unknown");
            }
        }
    }
}