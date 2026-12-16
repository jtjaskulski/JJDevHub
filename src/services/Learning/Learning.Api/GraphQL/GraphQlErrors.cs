using HotChocolate;

using Learning.Api.Endpoints;

namespace Learning.Api.GraphQL
{
    public static class GraphQlErrors
    {
        public static GraphQLException Of(string? acceptLanguage, string code)
        {
            IError error = ErrorBuilder.New()
                .SetMessage(ErrorTitles.For(code, acceptLanguage))
                .SetCode(code)
                .Build();
            return new GraphQLException(error);
        }
    }
}