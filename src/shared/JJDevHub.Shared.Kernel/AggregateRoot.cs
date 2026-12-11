namespace JJDevHub.Shared.Kernel
{
    public abstract class AggregateRoot : Entity
    {
        private readonly List<IDomainEvent> _uncommitted = [];

        protected AggregateRoot(Guid id)
            : base(id)
        {
        }

        public int Version { get; private set; }

        public IReadOnlyList<IDomainEvent> UncommittedEvents => _uncommitted.ToArray();

        public void Replay(IEnumerable<IDomainEvent> events)
        {
            ArgumentNullException.ThrowIfNull(events);
            IDomainEvent[] history = events.ToArray();
            foreach (IDomainEvent domainEvent in history)
            {
                ArgumentNullException.ThrowIfNull(domainEvent);
            }

            _uncommitted.Clear();
            Version = 0;
            foreach (IDomainEvent domainEvent in history)
            {
                Apply(domainEvent);
                Version++;
            }
        }

        protected void Raise(IDomainEvent domainEvent)
        {
            ArgumentNullException.ThrowIfNull(domainEvent);
            Apply(domainEvent);
            _uncommitted.Add(domainEvent);
            Version++;
        }

        protected abstract void Apply(IDomainEvent domainEvent);
    }
}