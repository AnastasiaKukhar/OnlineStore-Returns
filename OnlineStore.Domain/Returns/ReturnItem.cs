namespace OnlineStore.Domain.Returns;

// Позиція заявки на повернення: який товар, скільки штук і чому повертають.
public sealed class ReturnItem
{
    public Guid ProductId { get; }
    public string ProductName { get; }
    public int Quantity { get; private set; }
    public string Reason { get; }

    public ReturnItem(Guid productId, string productName, int quantity, string reason)
    {
        if (productId == Guid.Empty)
            throw new ArgumentException("Не вказано товар.", nameof(productId));
        if (string.IsNullOrWhiteSpace(productName))
            throw new ArgumentException("Назва товару не може бути порожньою.", nameof(productName));
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), quantity, "Кількість має бути більшою за 0.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Вкажіть причину повернення.", nameof(reason));

        ProductId = productId;
        ProductName = productName;
        Quantity = quantity;
        Reason = reason.Trim();
    }

    // Доступно лише в межах цієї збірки (його викликає ReturnRequest при повторному додаванні товару)
    internal void IncreaseQuantity(int amount)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Кількість має бути більшою за 0.");

        Quantity += amount;
    }
}
