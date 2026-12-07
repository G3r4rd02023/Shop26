using System.Data.Common;

namespace Shop.Contracts.Catalog;

public interface IProductWriter
{
    Task<bool> DecrementStockAsync(
        DbConnection connection,
        DbTransaction transaction,
        Guid productId,
        int quantity,
        decimal expectedPrice,
        CancellationToken cancellationToken = default);
}
