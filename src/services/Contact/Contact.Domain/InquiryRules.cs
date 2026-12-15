using JJDevHub.Shared.Kernel;

namespace Contact.Domain
{
    public static class InquiryRules
    {
        public const int MessageMax = 4000;

        public const int TopicMax = 200;

        public const int NameMax = 200;

        public const int EmailMax = 320;

        public const string MessageBlank = "contact.message.blank";

        public const string MessageTooLong = "contact.message.too_long";

        public const string TopicTooLong = "contact.topic.too_long";

        public const string NameBlank = "contact.name.blank";

        public const string NameTooLong = "contact.name.too_long";

        public const string EmailInvalid = "contact.email.invalid";

        public const string EmailMissing = "contact.email.missing";

        public const string StudentForbidden = "inquiry.student.forbidden";

        public static Result<string> Message(string? raw)
        {
            return Bounded(raw, MessageMax, MessageBlank, MessageTooLong);
        }

        public static Result<string?> Topic(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return Result<string?>.Ok(null);
            }

            string value = raw.Trim();
            if (value.Length > TopicMax)
            {
                return Result<string?>.Fail(ResultErrorKind.Invalid, TopicTooLong);
            }

            return Result<string?>.Ok(value);
        }

        public static Result<string> Name(string? raw)
        {
            return Bounded(raw, NameMax, NameBlank, NameTooLong);
        }

        public static Result<string> Email(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return Result<string>.Fail(ResultErrorKind.Invalid, EmailInvalid);
            }

            string value = raw.Trim().ToLowerInvariant();
            if (!HasEmailShape(value))
            {
                return Result<string>.Fail(ResultErrorKind.Invalid, EmailInvalid);
            }

            return Result<string>.Ok(value);
        }

        private static Result<string> Bounded(string? raw, int max, string blank, string tooLong)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return Result<string>.Fail(ResultErrorKind.Invalid, blank);
            }

            string value = raw.Trim();
            if (value.Length > max)
            {
                return Result<string>.Fail(ResultErrorKind.Invalid, tooLong);
            }

            return Result<string>.Ok(value);
        }

        private static bool HasEmailShape(string value)
        {
            if (value.Length is 0 or > EmailMax)
            {
                return false;
            }

            foreach (char character in value)
            {
                if (char.IsWhiteSpace(character))
                {
                    return false;
                }
            }

            int at = value.IndexOf('@');
            if (at <= 0 || at != value.LastIndexOf('@') || at == value.Length - 1)
            {
                return false;
            }

            string domain = value[(at + 1)..];
            int dot = domain.IndexOf('.');
            if (dot <= 0 || dot == domain.Length - 1)
            {
                return false;
            }

            return !domain.StartsWith('.') && !domain.EndsWith('.');
        }
    }
}