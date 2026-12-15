namespace Contact.Application.Ports
{
    public interface ICurrentActor
    {
        string Name { get; }

        bool IsStudent { get; }

        string Email { get; }
    }
}