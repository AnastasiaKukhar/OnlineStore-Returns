using OnlineStore.Domain.Enums;

namespace OnlineStore.Domain.Returns;

// Правила, які залежать від замовлення (R4, R5). Клас не знає про базу даних: приймає прості значення,
// тому правила перевіряються звичайними тестами без DbContext.
public static class ReturnPolicy
{
    // R4: повернути можна лише оплачене замовлення
    public static void EnsureOrderCanBeReturned(OrderStatus orderStatus)
    {
        if (orderStatus != OrderStatus.Paid)
            throw new InvalidOperationException($"Повернення можливе лише для оплаченого замовлення (поточний статус: {orderStatus}).");
    }

    // R5: товар має бути в замовленні, а кількість до повернення не більша за замовлену
    public static void EnsureItemsMatchOrder(
        IReadOnlyDictionary<Guid, int> orderedQuantities,
        IEnumerable<(Guid ProductId, int Quantity)> requested)
    {
        ArgumentNullException.ThrowIfNull(orderedQuantities);
        ArgumentNullException.ThrowIfNull(requested);

        foreach (var group in requested.GroupBy(r => r.ProductId))
        {
            if (!orderedQuantities.TryGetValue(group.Key, out var ordered))
                throw new DomainRuleViolationException("ReturnProductNotInOrder", $"Товару {group.Key} немає в замовленні.");

            var total = group.Sum(r => r.Quantity);
            if (total > ordered)
                throw new DomainRuleViolationException(
                    "ReturnQuantityExceedsOrdered",
                    $"Для товару {group.Key} можна повернути не більше {ordered} шт., а запитано {total}.");
        }
    }
}
