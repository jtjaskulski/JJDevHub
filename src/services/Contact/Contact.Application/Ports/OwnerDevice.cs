namespace Contact.Application.Ports
{
    public sealed record OwnerDevice(string Token, string OwnerSub, string Platform);
}