namespace Cv.Application.UseCases.Commands
{
    public sealed record RemoveSkillCommand(Guid Id, int ExpectedVersion);
}