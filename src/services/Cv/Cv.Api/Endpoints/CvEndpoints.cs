using Cv.Application.ReadModels;

using JJDevHub.Auth;

using Microsoft.AspNetCore.Mvc;

namespace Cv.Api.Endpoints
{
    public static class CvEndpoints
    {
        public static void Map(WebApplication app)
        {
            app.MapGet("/", ReadPublicAsync)
                .AllowAnonymous()
                .Produces<PublicCv>(StatusCodes.Status200OK, "application/json");
            app.MapGet("/manage", ReadManagedAsync)
                .RequireAuthorization(AuthRules.Owner)
                .Produces<ManagedCv>(StatusCodes.Status200OK, "application/json");
        }

        private static async Task<IResult> ReadPublicAsync([FromServices] ICvQueries queries, CancellationToken cancellationToken)
        {
            PublicCv page = await queries.ReadPublicAsync(cancellationToken);
            return Results.Ok(page);
        }

        private static async Task<IResult> ReadManagedAsync([FromServices] ICvQueries queries, CancellationToken cancellationToken)
        {
            ManagedCv page = await queries.ReadManagedAsync(cancellationToken);
            return Results.Ok(page);
        }
    }
}