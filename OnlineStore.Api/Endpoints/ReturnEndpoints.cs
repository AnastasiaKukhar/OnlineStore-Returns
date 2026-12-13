using OnlineStore.Api.Contracts;
using OnlineStore.Api.Returns;
using OnlineStore.Domain;

namespace OnlineStore.Api.Endpoints;

public static class ReturnEndpoints
{
    public static IEndpointRouteBuilder MapReturnEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/returns").WithTags("Returns");

        group.MapGet("/", (string? status, ReturnApplicationService service, CancellationToken ct) =>
                Execute(async () => Results.Ok(await service.ListAsync(status, ct))))
            .WithName("GetReturns")
            .WithSummary("Список заявок на повернення (необов'язковий фільтр ?status=Pending|Approved|Rejected)")
            .Produces<IReadOnlyList<ReturnResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        group.MapGet("/{id:guid}", (Guid id, ReturnApplicationService service, CancellationToken ct) =>
                Execute(async () => Results.Ok(await service.GetAsync(id, ct))))
            .WithName("GetReturn")
            .WithSummary("Заявка на повернення за ідентифікатором")
            .Produces<ReturnResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", (CreateReturnRequest request, ReturnApplicationService service, CancellationToken ct) =>
                Execute(async () =>
                {
                    var created = await service.CreateAsync(request, ct);
                    return Results.Created($"/returns/{created.Id}", created);   // 201 + Location
                }))
            .WithName("CreateReturn")
            .WithSummary("Створити заявку на повернення оплаченого замовлення")
            .Produces<ReturnResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{id:guid}/approve", (Guid id, ReturnApplicationService service, CancellationToken ct) =>
                Execute(async () => Results.Ok(await service.ApproveAsync(id, ct))))
            .WithName("ApproveReturn")
            .WithSummary("Схвалити заявку (потрібна хоча б одна позиція)")
            .Produces<ReturnResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        // Параметр request необов'язковий: нульовий (null) тип дозволяє викликати маршрут без тіла запиту
        group.MapPost("/{id:guid}/reject", (Guid id, RejectReturnRequest? request, ReturnApplicationService service, CancellationToken ct) =>
                Execute(async () => Results.Ok(await service.RejectAsync(id, request?.Note, ct))))
            .WithName("RejectReturn")
            .WithSummary("Відхилити заявку (необов'язковий коментар note)")
            .Produces<ReturnResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    // Перетворює винятки сервісу на HTTP-відповіді в єдиному форматі problem+json
    private static async Task<IResult> Execute(Func<Task<IResult>> action)
    {
        try
        {
            return await action();
        }
        catch (ReturnValidationException ex)
        {
            return Results.ValidationProblem(ex.Errors.ToDictionary(e => e.Key, e => e.Value));
        }
        catch (ArgumentException ex)
        {
            // некоректне значення, яке відхилила domain-модель (наприклад, надто довгий коментар)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                [ex.ParamName ?? "request"] = [WithoutParameterSuffix(ex.Message)]
            });
        }
        catch (KeyNotFoundException ex)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Resource not found", detail: ex.Message);
        }
        catch (DomainRuleViolationException ex)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Business rule violated",
                detail: ex.Message,
                extensions: new Dictionary<string, object?> { ["ruleName"] = ex.RuleName });
        }
        catch (InvalidOperationException ex)
        {
            // стан не дозволяє дію: порожня заявка, рішення вже ухвалено, замовлення не оплачене
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Action not allowed in current state", detail: ex.Message);
        }
    }

    // ArgumentException додає до повідомлення " (Parameter 'x')": у відповіді API це зайве
    private static string WithoutParameterSuffix(string message)
    {
        var index = message.IndexOf(" (Parameter", StringComparison.Ordinal);
        return index < 0 ? message : message[..index];
    }
}
