namespace Learning.Application.Ports
{
    public interface ICorrelationId
    {
        string Current { get; }
    }
}