namespace Identity.Application.UseCases.Commands
{
    public sealed record SeedOwnerCommand(string Email, string Password)
    {
        public override string ToString()
        {
            return "SeedOwnerCommand { Email = " + Email + " }";
        }
    }
}