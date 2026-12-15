using OnlineStore.Domain;
using OnlineStore.Domain.Enums;
using OnlineStore.Domain.Returns;

namespace OnlineStore.Tests.Returns;

public class ReturnPolicyTests
{
    [Fact]
    public void EnsureOrderCanBeReturned_ForPaidOrder_DoesNotThrow()
    {
        var exception = Record.Exception(() => ReturnPolicy.EnsureOrderCanBeReturned(OrderStatus.Paid));

        Assert.Null(exception);
    }

    [Theory]
    [InlineData(OrderStatus.Created)]
    [InlineData(OrderStatus.Cancelled)]
    public void EnsureOrderCanBeReturned_ForUnpaidOrder_ThrowsInvalidOperation(OrderStatus status)
    {
        Assert.Throws<InvalidOperationException>(() => ReturnPolicy.EnsureOrderCanBeReturned(status));
    }

    [Fact]
    public void EnsureItemsMatchOrder_WhenQuantityExceedsOrdered_ThrowsDomainRuleViolation()
    {
        var productId = Guid.NewGuid();
        var ordered = new Dictionary<Guid, int> { [productId] = 2 };

        var exception = Assert.Throws<DomainRuleViolationException>(
            () => ReturnPolicy.EnsureItemsMatchOrder(ordered, [(productId, 3)]));

        Assert.Equal("ReturnQuantityExceedsOrdered", exception.RuleName);
    }

    [Fact]
    public void EnsureItemsMatchOrder_WhenProductNotInOrder_ThrowsDomainRuleViolation()
    {
        var ordered = new Dictionary<Guid, int> { [Guid.NewGuid()] = 1 };

        var exception = Assert.Throws<DomainRuleViolationException>(
            () => ReturnPolicy.EnsureItemsMatchOrder(ordered, [(Guid.NewGuid(), 1)]));

        Assert.Equal("ReturnProductNotInOrder", exception.RuleName);
    }

    [Fact]
    public void EnsureItemsMatchOrder_SumsRepeatedProductBeforeComparing()
    {
        var productId = Guid.NewGuid();
        var ordered = new Dictionary<Guid, int> { [productId] = 2 };

        // 1 + 2 = 3 > 2: перевірка рахує повторювані позиції разом
        Assert.Throws<DomainRuleViolationException>(
            () => ReturnPolicy.EnsureItemsMatchOrder(ordered, [(productId, 1), (productId, 2)]));
    }

    [Fact]
    public void EnsureItemsMatchOrder_WithinOrderedQuantity_DoesNotThrow()
    {
        var productId = Guid.NewGuid();
        var ordered = new Dictionary<Guid, int> { [productId] = 2 };

        var exception = Record.Exception(() => ReturnPolicy.EnsureItemsMatchOrder(ordered, [(productId, 2)]));

        Assert.Null(exception);
    }
}
