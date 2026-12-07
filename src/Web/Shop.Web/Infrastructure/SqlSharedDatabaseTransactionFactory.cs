using System.Data.Common;
using Microsoft.Data.SqlClient;
using Shop.Contracts.Persistence;

namespace Shop.Web.Infrastructure;

public sealed class SqlSharedDatabaseTransactionFactory(IConfiguration configuration)
    : ISharedDatabaseTransactionFactory
{
    public async Task<ISharedDatabaseTransaction> BeginAsync(
        CancellationToken cancellationToken = default)
    {
        var connectionString = configuration.GetConnectionString("ShopDatabase")
            ?? throw new InvalidOperationException("Falta configurar ConnectionStrings:ShopDatabase.");
        var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        try
        {
            var transaction = await connection.BeginTransactionAsync(cancellationToken);
            return new SqlSharedDatabaseTransaction(connection, transaction);
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    private sealed class SqlSharedDatabaseTransaction(
        DbConnection connection,
        DbTransaction transaction) : ISharedDatabaseTransaction
    {
        public DbConnection Connection { get; } = connection;
        public DbTransaction Transaction { get; } = transaction;

        public Task CommitAsync(CancellationToken cancellationToken = default) =>
            Transaction.CommitAsync(cancellationToken);

        public async ValueTask DisposeAsync()
        {
            await Transaction.DisposeAsync();
            await Connection.DisposeAsync();
        }
    }
}
