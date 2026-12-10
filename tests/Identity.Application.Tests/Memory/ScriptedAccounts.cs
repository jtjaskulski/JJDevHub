using Identity.Application.Ports;
using Identity.Domain;

namespace Identity.Application.Tests.Memory
{
    internal sealed class ScriptedAccounts : IAccountRepository
    {
        private readonly List<Account> _committed = [];

        private Account? _pending;

        public int AddCalls { get; private set; }

        public Exception? SaveFailure { get; set; }

        public Action? OnSaveFailure { get; set; }

        public IReadOnlyList<Account> Committed => _committed;

        public void CommitExisting(Account account)
        {
            _committed.Add(account);
        }

        public Task AddAsync(Account account, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            AddCalls++;
            _pending = account;
            return Task.CompletedTask;
        }

        public Task<Account?> FindOwnerAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Account? owner = null;
            foreach (Account account in _committed)
            {
                if (account.Role == Account.Owner)
                {
                    owner = account;
                }
            }

            return Task.FromResult(owner);
        }

        public Task<Account?> FindByEmailAsync(string email, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string normalized = Account.NormalizeEmail(email);
            Account? found = null;
            foreach (Account account in _committed)
            {
                if (account.Email == normalized)
                {
                    found = account;
                }
            }

            return Task.FromResult(found);
        }

        public Task<Account?> FindByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Account? found = null;
            foreach (Account account in _committed)
            {
                if (account.Id == id)
                {
                    found = account;
                }
            }

            return Task.FromResult(found);
        }

        public void Save()
        {
            if (SaveFailure is not null)
            {
                _pending = null;
                Exception failure = SaveFailure;
                SaveFailure = null;
                OnSaveFailure?.Invoke();
                throw failure;
            }

            if (_pending is not null)
            {
                _committed.Add(_pending);
                _pending = null;
            }
        }
    }
}