namespace Contact.Api.Endpoints
{
    public sealed class InquiryCreated(Guid id) : IResult
    {
        public async Task ExecuteAsync(HttpContext httpContext)
        {
            httpContext.Response.StatusCode = StatusCodes.Status201Created;
            await httpContext.Response.WriteAsJsonAsync(new Body(id), httpContext.RequestAborted);
        }

        private sealed record Body(Guid Id);
    }
}