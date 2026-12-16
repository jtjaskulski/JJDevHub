namespace Contact.Application.UseCases.Commands
{
    public sealed record RegisterDeviceCommand(string OwnerSub, string? Token, string? Platform);
}