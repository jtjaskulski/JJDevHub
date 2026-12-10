namespace Identity.Application.UseCases
{
    public sealed record IssuedInvite(Guid Id, string Code, string Role, DateTimeOffset ExpiresAt);
}