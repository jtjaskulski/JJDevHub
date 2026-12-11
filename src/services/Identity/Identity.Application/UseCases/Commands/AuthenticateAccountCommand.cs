namespace Identity.Application.UseCases.Commands
{
    public sealed record AuthenticateAccountCommand(string Email, string Password);
}