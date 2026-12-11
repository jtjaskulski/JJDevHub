using JJDevHub.Shared.Kernel;

namespace JJDevHub.EventStore
{
    public readonly record struct StreamKey
    {
        private StreamKey(string value)
        {
            Value = value;
        }

        public string Value { get; } = "";

        public static Result<StreamKey> Create(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return Result<StreamKey>.Fail(ResultErrorKind.Invalid, "stream.key.blank");
            }

            return Result<StreamKey>.Ok(new StreamKey(value));
        }
    }
}