namespace Contact.Application.Ports
{
    public interface ICorrelationId
    {
        string Current { get; }
    }
}