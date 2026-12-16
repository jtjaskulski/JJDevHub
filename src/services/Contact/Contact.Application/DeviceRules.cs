using System.Text;

using JJDevHub.Shared.Kernel;

namespace Contact.Application
{
    public static class DeviceRules
    {
        public const int TokenMax = 4096;

        public const string TokenBlank = "contact.device.token.blank";

        public const string TokenTooLong = "contact.device.token.too_long";

        public const string PlatformInvalid = "contact.device.platform.invalid";

        private const int TokenBytesMax = 2000;

        public static Result<string> Token(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return Result<string>.Fail(ResultErrorKind.Invalid, TokenBlank);
            }

            string trimmed = raw.Trim();
            if (trimmed.Length > TokenMax || Encoding.UTF8.GetByteCount(trimmed) > TokenBytesMax)
            {
                return Result<string>.Fail(ResultErrorKind.Invalid, TokenTooLong);
            }

            return Result<string>.Ok(trimmed);
        }

        public static Result<string> Platform(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return Result<string>.Fail(ResultErrorKind.Invalid, PlatformInvalid);
            }

            string trimmed = raw.Trim();
            if (trimmed is not ("android" or "ios"))
            {
                return Result<string>.Fail(ResultErrorKind.Invalid, PlatformInvalid);
            }

            return Result<string>.Ok(trimmed);
        }
    }
}