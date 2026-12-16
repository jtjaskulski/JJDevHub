namespace Contact.Api.Endpoints
{
    public sealed record RegisterDeviceBody(string? Token = null, string? Platform = null);
}