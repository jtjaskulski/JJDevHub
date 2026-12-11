using Identity.Application.Ports;

namespace Identity.Application.Tests.Memory
{
    internal sealed class ScriptedInbox : IInbox
    {
        private readonly HashSet<(string Consumer, Guid MessageId)> _seen = [];

        public Task<bool> TryRegisterAsync(string consumer, Guid messageId, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(_seen.Add((consumer, messageId)));
        }
    }
}
