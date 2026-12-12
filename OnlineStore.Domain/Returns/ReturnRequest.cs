namespace OnlineStore.Domain.Returns;

// Заявка на повернення товарів із замовлення. Тут живуть основні правила мініпроєкту:
//   R1: заявку без позицій не можна схвалити;
//   R2: після рішення (Approved або Rejected) статус змінити не можна;
//   R3: кількість у позиції більша за 0, позиції додаються лише до заявки без рішення.
// Усі зміни стану відбуваються тільки через методи класу (немає public set).
public sealed class ReturnRequest
{
    public const int MaxNoteLength = 500;

    private readonly List<ReturnItem> _items = new();

    public Guid Id { get; } = Guid.NewGuid();
    public Guid OrderId { get; }
    public ReturnStatus Status { get; private set; } = ReturnStatus.Pending;
    public string? DecisionNote { get; private set; }
    public IReadOnlyCollection<ReturnItem> Items => _items.AsReadOnly();

    public ReturnRequest(Guid orderId)
    {
        if (orderId == Guid.Empty)
            throw new ArgumentException("Не вказано замовлення.", nameof(orderId));

        OrderId = orderId;
    }

    public void AddItem(Guid productId, string productName, int quantity, string reason)
    {
        // 1. Перевірка аргументів (кидає конструктор ReturnItem), 2. перевірка стану, 3. зміна стану
        var item = new ReturnItem(productId, productName, quantity, reason);
        EnsurePending("додати позицію");

        var existing = _items.FirstOrDefault(i => i.ProductId == productId);
        if (existing is null)
            _items.Add(item);
        else
            existing.IncreaseQuantity(quantity);   // той самий товар двічі: кількості додаються
    }

    public void Approve()
    {
        EnsurePending("схвалити");

        if (_items.Count == 0)
            throw new InvalidOperationException("Не можна схвалити заявку без позицій.");

        Status = ReturnStatus.Approved;
    }

    public void Reject(string? note = null)
    {
        if (note is not null && note.Length > MaxNoteLength)
            throw new ArgumentException($"Коментар не може бути довшим за {MaxNoteLength} символів.", nameof(note));

        EnsurePending("відхилити");

        Status = ReturnStatus.Rejected;
        DecisionNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
    }

    private void EnsurePending(string action)
    {
        if (Status != ReturnStatus.Pending)
            throw new InvalidOperationException($"Рішення за заявкою вже ухвалено ({Status}): не можна {action}.");
    }
}
