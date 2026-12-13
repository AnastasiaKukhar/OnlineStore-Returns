namespace OnlineStore.Api.Returns;

// Помилка вхідних даних запиту (400 Bad Request). Містить помилки по полях.
public sealed class ReturnValidationException : Exception
{
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public ReturnValidationException(IReadOnlyDictionary<string, string[]> errors)
        : base("One or more validation errors occurred.")
    {
        Errors = errors;
    }

    public ReturnValidationException(string field, string message)
        : this(new Dictionary<string, string[]> { [field] = [message] })
    {
    }
}
