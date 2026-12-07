using System.Data.Common;

namespace Shop.Contracts.Persistence;

public interface ISharedDatabaseTransactionFactory
{
    Task<ISharedDatabaseTransaction> BeginAsync(
        CancellationToken cancellationToken = default);
}

public interface ISharedDatabaseTransaction : IAsyncDisposable
{
    DbConnection Connection { get; }
    DbTransaction Transaction { get; }
    Task CommitAsync(CancellationToken cancellationToken = default);
}
