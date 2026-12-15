using Microsoft.EntityFrameworkCore;
using OnlineStore.Api.Contracts;
using OnlineStore.Api.Persistence;
using OnlineStore.Domain.Enums;
using OnlineStore.Domain.Returns;

namespace OnlineStore.Api.Returns;

// Прикладний сервіс заявок на повернення: координує завантаження даних, правила й збереження.
// Правила R1-R3 живуть у ReturnRequest, R4-R5 у ReturnPolicy; цей клас лише викликає їх у правильному порядку.
//
// Помилки передаються винятками, а endpoint перетворює їх на HTTP-статуси:
//   KeyNotFoundException            -> 404 Not Found
//   ReturnValidationException       -> 400 Bad Request (некоректні дані запиту)
//   DomainRuleViolationException    -> 400 Bad Request (порушено правило R5)
//   InvalidOperationException       -> 409 Conflict (стан не дозволяє дію: R1, R2, R4)
public sealed class ReturnApplicationService(OnlineStoreDbContext db, ILogger<ReturnApplicationService> logger)
{
    // Два одночасні рішення щодо однієї заявки виконуються по черзі (замок в межах одного процесу)
    private static readonly SemaphoreSlim DecisionLock = new(1, 1);

    public async Task<IReadOnlyList<ReturnResponse>> ListAsync(string? status, CancellationToken ct)
    {
        string? statusName = null;
        if (status is not null)
        {
            statusName = Enum.GetNames<ReturnStatus>()
                .FirstOrDefault(n => string.Equals(n, status, StringComparison.OrdinalIgnoreCase));
            if (statusName is null)
            {
                throw new ReturnValidationException(
                    "status",
                    $"Unknown status. Allowed values: {string.Join(", ", Enum.GetNames<ReturnStatus>())}.");
            }
        }

        // Читання без відстеження змін: швидше й дешевше
        IQueryable<ReturnRequestRow> query = db.ReturnRequests.AsNoTracking().Include(r => r.Items);
        if (statusName is not null)
            query = query.Where(r => r.Status == statusName);

        var rows = await query.OrderBy(r => r.CreatedAtUtc).ToListAsync(ct);
        return rows.Select(row => row.ToResponse()).ToList();
    }

    public async Task<ReturnResponse> GetAsync(Guid id, CancellationToken ct)
    {
        var row = await db.ReturnRequests.AsNoTracking().Include(r => r.Items).FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new KeyNotFoundException($"Return request {id} does not exist.");

        return row.ToResponse();
    }

    public async Task<ReturnResponse> CreateAsync(CreateReturnRequest request, CancellationToken ct)
    {
        // 1. Замовлення має існувати (інакше 404)
        var order = await db.Orders.AsNoTracking().Include(o => o.Lines).FirstOrDefaultAsync(o => o.Id == request.OrderId, ct)
            ?? throw new KeyNotFoundException($"Order {request.OrderId} does not exist.");

        // 2. Перевірка даних запиту (400)
        var items = request.Items ?? [];
        var errors = new Dictionary<string, string[]>();
        for (var i = 0; i < items.Count; i++)
        {
            if (items[i].ProductId == Guid.Empty)
                errors[$"items[{i}].productId"] = ["Product id is required."];
            if (items[i].Quantity <= 0)
                errors[$"items[{i}].quantity"] = ["Quantity must be greater than zero."];
            if (string.IsNullOrWhiteSpace(items[i].Reason))
                errors[$"items[{i}].reason"] = ["Reason is required."];
        }

        if (errors.Count > 0)
            throw new ReturnValidationException(errors);

        // 3. R4: повернути можна лише оплачене замовлення (409)
        ReturnPolicy.EnsureOrderCanBeReturned(Enum.Parse<OrderStatus>(order.Status));

        // 4. R5: товар є в замовленні, а кількість не перевищує замовлену (400)
        var orderedQuantities = order.Lines
            .GroupBy(l => l.ProductId)
            .ToDictionary(g => g.Key, g => g.Sum(l => l.Quantity));
        ReturnPolicy.EnsureItemsMatchOrder(orderedQuantities, items.Select(i => (i.ProductId, i.Quantity)));

        // 5. Заявка створюється через domain-модель (правила R1-R3), назви товарів беруться із замовлення
        var productNames = order.Lines
            .GroupBy(l => l.ProductId)
            .ToDictionary(g => g.Key, g => g.First().ProductName);

        var returnRequest = new ReturnRequest(order.Id);
        foreach (var item in items)
            returnRequest.AddItem(item.ProductId, productNames[item.ProductId], item.Quantity, item.Reason!);

        var row = returnRequest.ToRow(DateTime.UtcNow);
        db.ReturnRequests.Add(row);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Return request {ReturnId} created for order {OrderId} with {ItemsCount} item(s)", row.Id, row.OrderId, row.Items.Count);
        return row.ToResponse();
    }

    public Task<ReturnResponse> ApproveAsync(Guid id, CancellationToken ct) =>
        DecideAsync(id, request => request.Approve(), ct);

    public Task<ReturnResponse> RejectAsync(Guid id, string? note, CancellationToken ct) =>
        DecideAsync(id, request => request.Reject(note), ct);

    private async Task<ReturnResponse> DecideAsync(Guid id, Action<ReturnRequest> decision, CancellationToken ct)
    {
        await DecisionLock.WaitAsync(ct);
        try
        {
            // Тут запис відстежується (без AsNoTracking): змінені поля збереже SaveChangesAsync
            var row = await db.ReturnRequests.Include(r => r.Items).FirstOrDefaultAsync(r => r.Id == id, ct)
                ?? throw new KeyNotFoundException($"Return request {id} does not exist.");

            var request = row.ToDomain();   // відновлюємо domain-об'єкт зі стану в базі
            decision(request);              // правила R1-R2 перевіряє domain; при порушенні буде виняток, стан бази не змінюється

            row.Status = request.Status.ToString();
            row.DecisionNote = request.DecisionNote;
            row.DecidedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);

            logger.LogInformation("Return request {ReturnId} is now {Status}", row.Id, row.Status);
            return row.ToResponse();
        }
        finally
        {
            DecisionLock.Release();
        }
    }
}
