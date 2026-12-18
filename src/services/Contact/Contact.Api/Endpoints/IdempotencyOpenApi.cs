using Microsoft.AspNetCore.Builder;
using Microsoft.OpenApi;

namespace Contact.Api.Endpoints
{
    public static class IdempotencyOpenApi
    {
        public static RouteHandlerBuilder Document(RouteHandlerBuilder builder)
        {
            return builder.AddOpenApiOperationTransformer((operation, context, cancellationToken) =>
            {
                _ = context;
                cancellationToken.ThrowIfCancellationRequested();
                operation.Parameters ??= [];
                operation.Parameters.Add(new OpenApiParameter
                {
                    Name = "Idempotency-Key",
                    In = ParameterLocation.Header,
                    Required = true,
                    Schema = new OpenApiSchema { Type = JsonSchemaType.String },
                });
                return Task.CompletedTask;
            });
        }
    }
}