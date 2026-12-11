using News.Application.Ports;

namespace News.Application
{
    public sealed class FixedCorrelationId : ICorrelationId
    {
        public const string Value = "00000000000000000000000000000001";

        public string Current => Value;
    }
}