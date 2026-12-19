using Contact.Application.Ports;

using Microsoft.Extensions.Logging;

namespace Contact.Push
{
    public sealed class PushLog(ILogger<PushLog> logger) : IPushLog
    {
        public void Info(string message)
        {
            logger.LogInformation("{PushMessage}", message);
        }
    }
}