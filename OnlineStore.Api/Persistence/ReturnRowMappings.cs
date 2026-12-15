using OnlineStore.Api.Contracts;
using OnlineStore.Domain.Returns;

namespace OnlineStore.Api.Persistence;

// Перетворення між domain entity ReturnRequest і класами збереження. Domain-модель не змінюється заради EF Core.
public static class ReturnRowMappings
{
    // ReturnRequest -> ReturnRequestRow (для збереження нової заявки)
    public static ReturnRequestRow ToRow(this ReturnRequest request, DateTime createdAtUtc) => new()
    {
        Id = request.Id,
        OrderId = request.OrderId,
        Status = request.Status.ToString(),
        DecisionNote = request.DecisionNote,
        CreatedAtUtc = createdAtUtc,
        DecidedAtUtc = null,
        Items = request.Items.Select(item => new ReturnItemRow
        {
            Id = Guid.NewGuid(),
            ReturnRequestRowId = request.Id,
            ProductId = item.ProductId,
            ProductName = item.ProductName,
            Quantity = item.Quantity,
            Reason = item.Reason
        }).ToList()
    };

    public static ReturnResponse ToResponse(this ReturnRequestRow row) => new(
        row.Id,
        row.OrderId,
        row.Status,
        row.DecisionNote,
        row.CreatedAtUtc,
        row.DecidedAtUtc,
        row.Items
            .Select(i => new ReturnItemResponse(i.ProductId, i.ProductName, i.Quantity, i.Reason))
            .ToList());

    // ReturnRequestRow -> ReturnRequest. Стан domain-об'єкта не можна задати напряму, тому його відновлюють
    // відтворенням допустимих переходів: створити -> додати позиції -> (схвалити | відхилити).
    // Так правила R1-R3 діють і для заявок, прочитаних із бази.
    public static ReturnRequest ToDomain(this ReturnRequestRow row)
    {
        var request = new ReturnRequest(row.OrderId);

        foreach (var item in row.Items)
            request.AddItem(item.ProductId, item.ProductName, item.Quantity, item.Reason);

        switch (row.Status)
        {
            case nameof(ReturnStatus.Pending):
                break;
            case nameof(ReturnStatus.Approved):
                request.Approve();
                break;
            case nameof(ReturnStatus.Rejected):
                request.Reject(row.DecisionNote);
                break;
            default:
                throw new InvalidOperationException($"Невідомий статус заявки: {row.Status}.");
        }

        return request;
    }
}
