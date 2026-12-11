using Cv.Infrastructure.Read;

namespace Cv.Projector
{
    public sealed record IntegrationRead(bool Persist, Guid? MessageId, TechnologyCopy? Copy);
}