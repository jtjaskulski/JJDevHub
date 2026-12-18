using Contact.Application.UseCases.Commands;
using Contact.Application.UseCases.Handlers;

using JJDevHub.Auth;
using JJDevHub.Shared.Kernel;

namespace Contact.Api.Endpoints
{
    public static class InquiryEndpoints
    {
        public static void Map(WebApplication app)
        {
            RouteGroupBuilder group = app.MapGroup("/inquiries");
            group.AddEndpointFilter<InquiryIdempotencyFilter>();
            IdempotencyOpenApi.Document(group.MapPost("/student", ReceiveStudentAsync)
                .RequireAuthorization(AuthRules.Student)
                .WithMetadata(new InquiryScope("receive-student-inquiry")));
            IdempotencyOpenApi.Document(group.MapPost("/recruiter", ReceiveRecruiterAsync)
                .AllowAnonymous()
                .WithMetadata(new InquiryScope("receive-recruiter-inquiry")));
        }

        private static async Task<IResult> ReceiveStudentAsync(
            StudentInquiryBody body,
            ReceiveStudentInquiryHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            Result<Guid> received = await handler.HandleAsync(
                new ReceiveStudentInquiryCommand(body.Topic, body.Message),
                cancellationToken);
            if (!received.IsSuccess)
            {
                return ProblemResults.From(httpContext, received.Error);
            }

            return new InquiryCreated(received.Value);
        }

        private static async Task<IResult> ReceiveRecruiterAsync(
            RecruiterInquiryBody body,
            ReceiveRecruiterInquiryHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            Result<Guid> received = await handler.HandleAsync(
                new ReceiveRecruiterInquiryCommand(body.Name, body.Email, body.Message),
                cancellationToken);
            if (!received.IsSuccess)
            {
                return ProblemResults.From(httpContext, received.Error);
            }

            return new InquiryCreated(received.Value);
        }
    }
}