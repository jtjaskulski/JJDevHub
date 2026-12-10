namespace Learning.Application.Ports
{
    public interface IWorkScope
    {
        Task<IWork> BeginAsync(CancellationToken cancellationToken);
    }
}
