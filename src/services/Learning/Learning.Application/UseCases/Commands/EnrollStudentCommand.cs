namespace Learning.Application.UseCases.Commands
{
    public sealed record EnrollStudentCommand(
        Guid MessageId,
        Guid RegistrationId,
        string Subject,
        string? CorrelationId);
}
