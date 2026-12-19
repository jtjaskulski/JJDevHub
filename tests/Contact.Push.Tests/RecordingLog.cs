using Contact.Application.Ports;

namespace Contact.Push.Tests
{
    internal sealed class RecordingLog : IPushLog
    {
        public List<string> Lines { get; } = [];

        public void Info(string message)
        {
            Lines.Add(message);
        }
    }
}