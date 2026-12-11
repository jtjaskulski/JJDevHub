using JJDevHub.Shared.Kernel;

namespace Cv.Domain
{
    internal static class SectionRules
    {
        public static Result Require(LocalizedText text, TimeProvider clock)
        {
            ArgumentNullException.ThrowIfNull(text);
            ArgumentNullException.ThrowIfNull(clock);
            if (text.IsBlank)
            {
                return Result.Fail(ResultErrorKind.Invalid, "cv.text.blank");
            }

            return Result.Ok();
        }

        public static Result RequireClock(TimeProvider clock)
        {
            ArgumentNullException.ThrowIfNull(clock);
            return Result.Ok();
        }
    }
}