using GreenDonut;

using HotChocolate.Execution.Configuration;

using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Learning.Api.GraphQL
{
    public static class LearningGraphQl
    {
        public static void Add(WebApplicationBuilder builder)
        {
            int depth = Required(builder.Configuration, "Learning:GraphQL:MaxExecutionDepth");
            int nodes = Required(builder.Configuration, "Learning:GraphQL:MaxAllowedNodes");
            IRequestExecutorBuilder graphql = builder
                .AddGraphQL()
                .AddQueryType<Query>()
                .AddMutationType<Mutation>()
                .AddAuthorization()
                .AddTypeExtension<TechnologyNodeExtensions>()
                .AddTypeExtension<CourseNodeExtensions>()
                .AddMaxExecutionDepthRule(depth, skipIntrospectionFields: true, allowRequestOverrides: false)
                .ModifyParserOptions(options => options.MaxAllowedNodes = nodes)
                .ModifyRequestOptions(options =>
                    options.IncludeExceptionDetails = builder.Environment.IsDevelopment())
                .ModifyServerOptions(options =>
                {
                    options.EnableGetRequests = false;
                    options.Tool.Enable = builder.Environment.IsDevelopment();
                });
            RegisterLoader<CourseByTechnologyLoader>(builder.Services);
            RegisterLoader<TechnologyBySlugLoader>(builder.Services);
            ApplyCost(builder.Configuration, graphql);
        }

        public static void Map(WebApplication app)
        {
            app.MapGraphQL("/graphql").AllowAnonymous();
            if (!app.Environment.IsDevelopment())
            {
                return;
            }

            app.MapNitroApp("/graphql/ui", "/graphql").AllowAnonymous();
        }

        private static void RegisterLoader<TLoader>(IServiceCollection services)
            where TLoader : class, IDataLoader
        {
            services.RemoveAll<TLoader>();
            services.AddDataLoader<TLoader>();
        }

        private static void ApplyCost(IConfiguration configuration, IRequestExecutorBuilder graphql)
        {
            int? fieldCost = configuration.GetValue<int?>("Learning:GraphQL:MaxFieldCost");
            if (fieldCost is not int maxFieldCost)
            {
                return;
            }

            int maxTypeCost = configuration.GetValue("Learning:GraphQL:MaxTypeCost", maxFieldCost);
            graphql.ModifyCostOptions(options =>
            {
                options.MaxFieldCost = maxFieldCost;
                options.MaxTypeCost = maxTypeCost;
            });
        }

        private static int Required(IConfiguration configuration, string key)
        {
            int? value = configuration.GetValue<int?>(key);
            if (value is not int number || number < 1)
            {
                throw new InvalidOperationException("Brak " + key + ".");
            }

            return number;
        }
    }
}