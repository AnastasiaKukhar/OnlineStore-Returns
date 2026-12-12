namespace OnlineStore.Api.Contracts;

// ---------- Запити (request DTO) ----------

public sealed record ReturnItemRequest(Guid ProductId, int Quantity, string? Reason);

// Items можна не передавати: тоді створюється заявка без позицій (її не можна схвалити, правило R1)
public sealed record CreateReturnRequest(Guid OrderId, IReadOnlyList<ReturnItemRequest>? Items);

// Тіло для відхилення необов'язкове
public sealed record RejectReturnRequest(string? Note);

// ---------- Відповіді (response DTO) ----------

public sealed record ReturnItemResponse(Guid ProductId, string ProductName, int Quantity, string Reason);

public sealed record ReturnResponse(
    Guid Id,
    Guid OrderId,
    string Status,
    string? DecisionNote,
    DateTime CreatedAtUtc,
    DateTime? DecidedAtUtc,
    IReadOnlyList<ReturnItemResponse> Items);
