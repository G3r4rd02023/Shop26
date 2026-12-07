using System.Data;
using System.Data.Common;
using Shop.Contracts.Cart;

namespace Shop.Modules.Cart.Infrastructure;

internal sealed class CartCheckoutAccess : ICartCheckoutAccess
{
    public async Task<CartSnapshot?> GetForUpdateAsync(
        DbConnection connection,
        DbTransaction transaction,
        string cartToken,
        CancellationToken cancellationToken = default)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT c.Id, c.CartToken, l.Id, l.ProductId, l.ProductName, l.UnitPrice, l.Quantity
            FROM cart.Carts AS c WITH (UPDLOCK, HOLDLOCK)
            LEFT JOIN cart.CartLines AS l ON l.CartId = c.Id
            WHERE c.CartToken = @token AND c.ExpiresAt > SYSUTCDATETIME()
            ORDER BY l.ProductName;
            """;
        AddParameter(command, "@token", cartToken, DbType.String);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        Guid cartId = Guid.Empty;
        string token = cartToken;
        var lines = new List<CartLineSnapshot>();

        while (await reader.ReadAsync(cancellationToken))
        {
            cartId = reader.GetGuid(0);
            token = reader.GetString(1);
            if (reader.IsDBNull(2))
            {
                continue;
            }

            var price = reader.GetDecimal(5);
            var quantity = reader.GetInt32(6);
            lines.Add(new CartLineSnapshot(
                reader.GetGuid(2),
                reader.GetGuid(3),
                reader.GetString(4),
                price,
                quantity,
                price * quantity));
        }

        return cartId == Guid.Empty
            ? null
            : new CartSnapshot(cartId, token, lines, lines.Sum(line => line.Total));
    }

    public async Task ClearAsync(
        DbConnection connection,
        DbTransaction transaction,
        string cartToken,
        CancellationToken cancellationToken = default)
    {
        await using var delete = connection.CreateCommand();
        delete.Transaction = transaction;
        delete.CommandText = """
            DELETE line
            FROM cart.CartLines AS line
            INNER JOIN cart.Carts AS cart ON cart.Id = line.CartId
            WHERE cart.CartToken = @token;
            """;
        AddParameter(delete, "@token", cartToken, DbType.String);
        await delete.ExecuteNonQueryAsync(cancellationToken);

        await using var update = connection.CreateCommand();
        update.Transaction = transaction;
        update.CommandText = """
            UPDATE cart.Carts
            SET LastUpdatedAt = SYSUTCDATETIME(),
                ExpiresAt = DATEADD(day, 30, SYSUTCDATETIME())
            WHERE CartToken = @token;
            """;
        AddParameter(update, "@token", cartToken, DbType.String);
        var affected = await update.ExecuteNonQueryAsync(cancellationToken);
        if (affected != 1)
        {
            throw new InvalidOperationException("No se pudo vaciar el carrito al confirmar el pedido.");
        }
    }

    private static void AddParameter(
        DbCommand command,
        string name,
        object value,
        DbType type)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.DbType = type;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }
}
