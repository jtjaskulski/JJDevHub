using Learning.Domain;

using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Learning.Infrastructure.Persistence
{
    public sealed class SlugComparer : ValueComparer<Slug>
    {
        public SlugComparer()
            : base((left, right) => Equal(left, right), slug => Hash(slug), slug => slug)
        {
        }

        private static bool Equal(Slug left, Slug right)
        {
            return left.Value == right.Value;
        }

        private static int Hash(Slug slug)
        {
            if (slug.Value is null)
            {
                return 0;
            }

            return slug.Value.GetHashCode(StringComparison.Ordinal);
        }
    }
}