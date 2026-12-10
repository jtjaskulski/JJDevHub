namespace Identity.Api.Endpoints
{
    public sealed record InviteIssuedResponse(string Code, string Role, DateTimeOffset ExpiresAt);
}