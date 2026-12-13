using Microsoft.AspNetCore.Diagnostics;

namespace OnlineStore.Api.Infrastructure;

// Без цього обробника UseExceptionHandler() перетворював би зламаний JSON у тілі запиту (BadHttpRequestException)
// на 500 Internal Server Error. Це помилка клієнта, тому повертаємо 400 Bad Request у форматі problem+json.
// Усі інші винятки обробник не чіпає (повертає false): вони лишаються 500 без стека викликів.
public sealed class BadRequestExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not BadHttpRequestException badRequest)
            return false;

        httpContext.Response.StatusCode = badRequest.StatusCode;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails =
            {
                Status = badRequest.StatusCode,
                Title = "Bad request",
                // Загальний текст: подробиці розбору JSON клієнту не потрібні
                Detail = "The request body is missing or is not valid JSON."
            }
        });
    }
}
