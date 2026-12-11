using JJDevHub.Shared.Kernel;

namespace Identity.Api.Endpoints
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

        public static ProblemDocument Create(ResultError error, string correlationId)
        {
            return Create(StatusOf(error.Kind), error.Code, correlationId);
        }

        public static ProblemDocument Create(int status, string code, string correlationId)
        {
            return new ProblemDocument(code, code, status, correlationId);
        }
    }
}