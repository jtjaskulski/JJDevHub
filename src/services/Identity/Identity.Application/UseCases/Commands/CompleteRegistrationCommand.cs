namespace Identity.Application.UseCases.Commands
{
    public sealed record CompleteRegistrationCommand(Guid MessageId, Guid RegistrationId, bool Accepted);
}
