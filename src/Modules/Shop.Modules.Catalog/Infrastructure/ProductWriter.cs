using System.Data;
using System.Data.Common;
using Shop.Contracts.Catalog;

namespace Shop.Modules.Catalog.Infrastructure;

internal sealed class ProductWriter : IProductWriter
{
    public async Task<bool> DecrementStockAsync(
        DbConnection connection,
        DbTransaction transaction,
        Guid productId,
        int quantity,
        decimal expectedPrice,
        CancellationToken cancellationToken = default)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            UPDATE catalog.Products
            SET Stock = Stock - @quantity
            WHERE Id = @productId
              AND IsActive = 1
              AND Stock >= @quantity
              AND Price = @expectedPrice;
            """;

        AddParameter(command, "@productId", productId, DbType.Guid);
        AddParameter(command, "@quantity", quantity, DbType.Int32);
        AddParameter(command, "@expectedPrice", expectedPrice, DbType.Decimal, precision: 10, scale: 2);

        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    private static void AddParameter(
        DbCommand command,
        string name,
        object value,
        DbType type,
        byte? precision = null,
        byte? scale = null)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.DbType = type;
        parameter.Value = value;
        if (parameter is IDbDataParameter decimalParameter && precision.HasValue)
        {
            decimalParameter.Precision = precision.Value;
            decimalParameter.Scale = scale ?? 0;
        }

        command.Parameters.Add(parameter);
    }
}
