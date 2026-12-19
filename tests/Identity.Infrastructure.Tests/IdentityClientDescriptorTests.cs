using Identity.Infrastructure.OpenIddict;

using OpenIddict.Abstractions;

using Shouldly;

using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Identity.Infrastructure.Tests
{
    public sealed class IdentityClientDescriptorTests
    {
        [Fact]
        public void Web_client_redirects_are_localhost_and_the_product_host()
        {
            OpenIddictApplicationDescriptor web = IdentityClients.WebClient();

            web.ClientId.ShouldBe(IdentityClients.Web);
            web.ClientType.ShouldBe(ClientTypes.Public);
            string.IsNullOrEmpty(web.ClientSecret).ShouldBeTrue();
            web.RedirectUris.Count.ShouldBe(2);
            web.RedirectUris.ShouldContain(new Uri(IdentityClients.WebRedirect));
            web.RedirectUris.ShouldContain(new Uri(IdentityClients.WebProductionRedirect));
            web.Requirements.ShouldContain(Requirements.Features.ProofKeyForCodeExchange);
            IdentityClients.WebRedirect.ShouldBe("http://localhost:5173/callback");
            IdentityClients.WebProductionRedirect.ShouldBe("https://hub.jjdevhub.com/callback");
        }
    }
}