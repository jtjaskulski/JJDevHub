using JJDevHub.Shared.Kernel;

namespace Cv.Domain
{
    public readonly record struct Level
    {
        private Level(string value)
        {
            Value = value;
        }

        public string Value { get; }

        public static Result<Level> Create(string? raw)
        {
            Result<Slug> slug = Slug.Create(raw);
            if (!slug.IsSuccess)
            {
                return Result<Level>.Fail(ResultErrorKind.Invalid, "cv.skill.level_invalid");
            }

            return Result<Level>.Ok(new Level(slug.Value.Value));
        }
    }
}