using JJDevHub.Shared.Kernel;

namespace Learning.Api.Endpoints
{
    public static class ProblemDetailsMapper
    {
        public static int StatusOf(ResultErrorKind kind)
        {
            switch (kind)
            {
                case ResultErrorKind.Invalid:
                    return StatusCodes.Status422UnprocessableEntity;
                case ResultErrorKind.NotFound:
                    return StatusCodes.Status404NotFound;
                case ResultErrorKind.Conflict:
                    return StatusCodes.Status409Conflict;
                case ResultErrorKind.Forbidden:
                    return StatusCodes.Status403Forbidden;
                default:
                    return StatusCodes.Status500InternalServerError;
            }
        }

        public static ProblemDocument Create(ResultError error, string? acceptLanguage, string correlationId)
        {
            return Create(StatusOf(error.Kind), error.Code, acceptLanguage, correlationId);
        }

        public static ProblemDocument Create(int status, string code, string? acceptLanguage, string correlationId)
        {
            return new ProblemDocument(code, ErrorTitles.For(code, acceptLanguage), status, correlationId);
        }
    }
}