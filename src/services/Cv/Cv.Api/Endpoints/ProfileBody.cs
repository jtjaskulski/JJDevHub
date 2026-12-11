namespace Cv.Api.Endpoints
{
    public sealed record ProfileBody(string? HeadlinePl, string? HeadlineEn) : IIdempotentRequest;
}