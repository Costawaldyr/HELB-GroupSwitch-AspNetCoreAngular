using GroupSwitch.Data.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore.Storage;

namespace GroupSwitch.Data.Repositories
{
    internal class UserAccessTransaction : IUserAccessTransaction
    {
        private readonly IDbContextTransaction _transaction;

        public UserAccessTransaction(IDbContextTransaction transaction)
        {
            _transaction = transaction;
        }

        public Task CommitAsync(CancellationToken cancellationToken = default)
        {
            return _transaction.CommitAsync(cancellationToken);
        }

        public ValueTask DisposeAsync()
        {
            return _transaction.DisposeAsync();
        }
    }
}
