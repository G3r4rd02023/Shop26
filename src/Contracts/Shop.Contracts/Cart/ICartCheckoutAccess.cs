using System.Data.Common;

namespace Shop.Contracts.Cart;

public interface ICartCheckoutAccess
{
    Task<CartSnapshot?> GetForUpdateAsync(
        DbConnection connection,
        DbTransaction transaction,
        string cartToken,
        CancellationToken cancellationToken = default);

    Task ClearAsync(
        DbConnection connection,
        DbTransaction transaction,
        string cartToken,
        CancellationToken cancellationToken = default);
}
