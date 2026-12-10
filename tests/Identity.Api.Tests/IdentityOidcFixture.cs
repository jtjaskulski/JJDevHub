using Testcontainers.PostgreSql;

namespace Identity.Api.Tests
{
    public sealed class IdentityOidcFixture : IAsyncLifetime
    {
        private PostgreSqlContainer? _container;

        private IdentityOidcFactory? _factory;

        public string ConnectionString { get; private set; } = "";

        public IdentityOidcFactory Factory
        {
            get
            {
                if (_factory is null)
                {
                    throw new InvalidOperationException("Host testowy nie wstał.");
                }

                return _factory;
            }
        }

        public async ValueTask InitializeAsync()
        {
            _container = new PostgreSqlBuilder("postgres:18")
                .WithDatabase("identity_write")
                .Build();
            await _container.StartAsync();
            ConnectionString = _container.GetConnectionString();
            _factory = new IdentityOidcFactory(ConnectionString);
            using HttpClient client = _factory.CreateClient();
            using HttpResponseMessage response = await client.GetAsync(
                new Uri("/.well-known/openid-configuration", UriKind.Relative));
            if (!response.IsSuccessStatusCode)
            {
                string body = await response.Content.ReadAsStringAsync();
                throw new InvalidOperationException(response.StatusCode + " " + body);
            }
        }

        public async ValueTask DisposeAsync()
        {
            if (_factory is not null)
            {
                await _factory.DisposeAsync();
            }

            if (_container is not null)
            {
                await _container.DisposeAsync();
            }
        }
    }
}