namespace Identity.Api.Tests
{
    [CollectionDefinition(Name)]
    public sealed class IdentityOidcCollection : ICollectionFixture<IdentityOidcFixture>
    {
        public const string Name = "IdentityOidc";
    }
}