namespace Contact.Application.UseCases.Commands
{
    public sealed record RemoveDeviceCommand(string OwnerSub, string? Token);
}