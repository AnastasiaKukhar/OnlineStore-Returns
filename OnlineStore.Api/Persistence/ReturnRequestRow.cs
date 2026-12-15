namespace OnlineStore.Api.Persistence;

// Таблиця ReturnRequests. Зв'язки:
//   OrderId -> Orders        : багато заявок можуть належати одному замовленню (зовнішній ключ)
//   Items   -> ReturnItems   : одна заявка має багато позицій (one-to-many)
public sealed class ReturnRequestRow
{
    public Guid Id { get; set; }

    public Guid OrderId { get; set; }

    // Статус зберігається рядком: Pending, Approved, Rejected
    public string Status { get; set; } = "";

    public string? DecisionNote { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    // Час остаточного рішення; null, поки заявка очікує рішення
    public DateTime? DecidedAtUtc { get; set; }

    public List<ReturnItemRow> Items { get; set; } = new();
}
