namespace OnlineStore.Api.Persistence;

// Таблиця ReturnItems: позиція заявки. Назва товару копіюється на момент заявки (snapshot).
public sealed class ReturnItemRow
{
    public Guid Id { get; set; }

    // Зовнішній ключ на ReturnRequestRow
    public Guid ReturnRequestRowId { get; set; }

    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public int Quantity { get; set; }
    public string Reason { get; set; } = "";
}
