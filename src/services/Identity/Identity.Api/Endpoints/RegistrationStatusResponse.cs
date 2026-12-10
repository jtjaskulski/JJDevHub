namespace Identity.Api.Endpoints
{
    public sealed record RegistrationStatusResponse(Guid RegistrationId, string State);
}
