namespace Learning.Api.Endpoints
{
    public sealed class CreatedResponse : IResult
    {
        private readonly string _location;

        public CreatedResponse(string location)
        {
            _location = location;
        }

        public Task ExecuteAsync(HttpContext httpContext)
        {
            httpContext.Response.StatusCode = StatusCodes.Status201Created;
            httpContext.Response.Headers.Location = _location;
            return Task.CompletedTask;
        }
    }
}