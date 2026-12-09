using Learning.Domain;

using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Learning.Infrastructure.Persistence
{
    public sealed class LocalizedTextComparer : ValueComparer<LocalizedText>
    {
        public LocalizedTextComparer()
            : base((left, right) => Equal(left, right), text => Hash(text), text => Copy(text))
        {
        }

        private static bool Equal(LocalizedText? left, LocalizedText? right)
        {
            if (left is null || right is null)
            {
                return left is null && right is null;
            }

            return left.Polish == right.Polish
                && left.English == right.English
                && left.IsBlank == right.IsBlank;
        }

        private static int Hash(LocalizedText? text)
        {
            if (text is null)
            {
                return 0;
            }

            return HashCode.Combine(text.Polish, text.English, text.IsBlank);
        }

        private static LocalizedText Copy(LocalizedText? text)
        {
            if (text is null)
            {
                return LocalizedText.Empty;
            }

            return LocalizedText.Restore(text.Polish, text.English);
        }
    }
}