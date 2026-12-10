namespace Learning.Application.Ports
{
    public interface ICurrentActor
    {
        string Name { get; }

        bool IsOwner { get; }

        bool IsStudent { get; }
    }
}