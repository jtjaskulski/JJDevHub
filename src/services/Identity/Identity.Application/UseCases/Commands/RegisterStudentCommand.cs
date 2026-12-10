namespace Identity.Application.UseCases.Commands
{
    public sealed record RegisterStudentCommand(string Email, string Password, string Code, string? CorrelationId);
}
