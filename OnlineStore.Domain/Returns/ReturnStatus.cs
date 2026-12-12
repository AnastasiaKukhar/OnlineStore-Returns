namespace OnlineStore.Domain.Returns;

// Життєвий цикл заявки: Pending -> Approved або Rejected. Approved і Rejected остаточні.
public enum ReturnStatus
{
    Pending,
    Approved,
    Rejected
}
