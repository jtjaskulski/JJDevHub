using System.Globalization;
using System.Net;

using JJDevHub.Testing;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace JJDevHub.Gateway.Tests
{
    public sealed class HardeningGatewayFactory : WebApplicationFactory<Program>
    {
        private const string Closed = "http://127.0.0.1:1";

        private readonly string _identityOrigin;

        private readonly string _otherOrigins;

        private readonly int? _authPermitLimit;

        private readonly string? _environment;

        private readonly IPAddress? _remoteIp;

        private readonly string? _contactOrigin;

        private readonly string? _learningOrigin;

        private CountingOrigin? _neighbors;

        public HardeningGatewayFactory(
            string? identityOrigin = null,
            int? authPermitLimit = null,
            string? environment = null,
            IPAddress? remoteIp = null,
            string? contactOrigin = null,
            string? learningOrigin = null)
        {
            _authPermitLimit = authPermitLimit;
            _environment = environment;
            _remoteIp = remoteIp;
            _contactOrigin = contactOrigin;
            _learningOrigin = learningOrigin;
            if (identityOrigin is null)
            {
                _neighbors = CountingOrigin.Start();
                _identityOrigin = _neighbors.Address;
                _otherOrigins = _neighbors.Address;
            }
            else
            {
                _identityOrigin = identityOrigin;
                _otherOrigins = Closed;
            }
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            if (_environment is not null)
            {
                builder.UseEnvironment(_environment);
                builder.UseSetting(WebHostDefaults.EnvironmentKey, _environment);
            }

            builder.UseSetting("Auth:Authority", JwksStub.Shared.Authority);
            builder.UseSetting(
                "ReverseProxy:Clusters:identity:Destinations:destination:Address",
                _identityOrigin);
            builder.UseSetting("ReverseProxy:Clusters:news:Destinations:destination:Address", _otherOrigins);
            builder.UseSetting("ReverseProxy:Clusters:learning:Destinations:destination:Address", _otherOrigins);
            builder.UseSetting("ReverseProxy:Clusters:cv:Destinations:destination:Address", _otherOrigins);
            builder.UseSetting("ReverseProxy:Clusters:contact:Destinations:destination:Address", _otherOrigins);
            builder.UseSetting("ReverseProxy:Clusters:web:Destinations:destination:Address", _otherOrigins);
            if (_contactOrigin is not null)
            {
                builder.UseSetting("ReverseProxy:Clusters:contact:Destinations:destination:Address", _contactOrigin);
            }

            if (_learningOrigin is not null)
            {
                builder.UseSetting(
                    "ReverseProxy:Clusters:learning:Destinations:destination:Address",
                    _learningOrigin);
            }
            if (_authPermitLimit is int permitLimit)
            {
                builder.UseSetting(
                    "Hardening:AuthPermitLimit",
                    permitLimit.ToString(CultureInfo.InvariantCulture));
            }

            if (_remoteIp is IPAddress address)
            {
                builder.ConfigureTestServices(services =>
                {
                    services.AddSingleton<IStartupFilter>(new RemoteIpFilter(address));
                });
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                CountingOrigin? neighbors = _neighbors;
                _neighbors = null;
                neighbors?.Dispose();
            }

            base.Dispose(disposing);
        }

        private sealed class RemoteIpFilter(IPAddress address) : IStartupFilter
        {
            public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
            {
                return app =>
                {
                    app.Use(async (context, nextDelegate) =>
                    {
                        context.Connection.RemoteIpAddress = address;
                        await nextDelegate(context);
                    });
                    next(app);
                };
            }
        }
    }
}