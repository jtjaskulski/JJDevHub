using Learning.Application.Ports;

namespace Learning.Application
{
    public sealed class FixedCorrelationId : ICorrelationId
    {
        public const string Value = "00000000000000000000000000000001";

        public string Current => Value;
    }
}