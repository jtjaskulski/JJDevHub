using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;

using JJDevHub.Testing;

namespace Contact.Api.Tests
{
    public sealed class ContactApiFactory : WebApplicationFactory<Program>
    {
        private readonly ILoggerProvider? _logger;

        public ContactApiFactory(ILoggerProvider? logger = null)
        {
            _logger = logger;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting("Contact:Memory", "true");
            builder.UseSetting("Contact:SseKeepAliveSeconds", "1");
            builder.UseSetting("Auth:Authority", JwksStub.Shared.Authority);
            if (_logger is not null)
            {
                ILoggerProvider logger = _logger;
                builder.ConfigureLogging(logging => logging.AddProvider(logger));
            }
        }
    }
}
