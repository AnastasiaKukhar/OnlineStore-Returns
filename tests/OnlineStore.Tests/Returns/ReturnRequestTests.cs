using OnlineStore.Domain.Returns;

namespace OnlineStore.Tests.Returns;

public class ReturnRequestTests
{
    // Допоміжні методи створюють нові об'єкти для кожного тесту
    private static ReturnRequest CreateRequest() => new(Guid.NewGuid());

    private static ReturnRequest CreateRequestWithItem()
    {
        var request = CreateRequest();
        request.AddItem(Guid.NewGuid(), "Mouse", 1, "Не підійшла");
        return request;
    }

    [Fact]
    public void Approve_WithItems_SetsStatusApproved()
    {
        // Arrange
        var request = CreateRequestWithItem();

        // Act
        request.Approve();

        // Assert
        Assert.Equal(ReturnStatus.Approved, request.Status);
    }

    [Fact]
    public void Approve_WithoutItems_ThrowsAndKeepsPending()
    {
        var request = CreateRequest();

        Assert.Throws<InvalidOperationException>(() => request.Approve());

        Assert.Equal(ReturnStatus.Pending, request.Status);
    }

    [Fact]
    public void Approve_WhenAlreadyApproved_ThrowsAndKeepsApproved()
    {
        var request = CreateRequestWithItem();
        request.Approve();

        Assert.Throws<InvalidOperationException>(() => request.Approve());

        Assert.Equal(ReturnStatus.Approved, request.Status);
    }

    [Fact]
    public void Reject_AfterApprove_ThrowsAndKeepsApproved()
    {
        var request = CreateRequestWithItem();
        request.Approve();

        Assert.Throws<InvalidOperationException>(() => request.Reject("пізно"));

        Assert.Equal(ReturnStatus.Approved, request.Status);
        Assert.Null(request.DecisionNote);
    }

    [Fact]
    public void Approve_AfterReject_ThrowsAndKeepsRejected()
    {
        var request = CreateRequestWithItem();
        request.Reject();

        Assert.Throws<InvalidOperationException>(() => request.Approve());

        Assert.Equal(ReturnStatus.Rejected, request.Status);
    }

    [Fact]
    public void Reject_WithNote_StoresTrimmedNote()
    {
        var request = CreateRequest();

        request.Reject("  Гарантія закінчилась  ");

        Assert.Equal(ReturnStatus.Rejected, request.Status);
        Assert.Equal("Гарантія закінчилась", request.DecisionNote);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AddItem_WithNonPositiveQuantity_ThrowsAndKeepsRequestUnchanged(int quantity)
    {
        var request = CreateRequest();

        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => request.AddItem(Guid.NewGuid(), "Mouse", quantity, "Брак"));

        Assert.Equal("quantity", exception.ParamName);
        Assert.Empty(request.Items);
    }

    [Fact]
    public void AddItem_AfterDecision_ThrowsAndKeepsItems()
    {
        var request = CreateRequestWithItem();
        request.Approve();

        Assert.Throws<InvalidOperationException>(() => request.AddItem(Guid.NewGuid(), "Laptop", 1, "Брак"));

        Assert.Single(request.Items);
    }

    [Fact]
    public void AddItem_SameProductTwice_SumsQuantities()
    {
        var request = CreateRequest();
        var productId = Guid.NewGuid();

        request.AddItem(productId, "Mouse", 1, "Брак");
        request.AddItem(productId, "Mouse", 2, "Брак");

        var item = Assert.Single(request.Items);
        Assert.Equal(3, item.Quantity);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void AddItem_WithBlankReason_Throws(string reason)
    {
        var request = CreateRequest();

        var exception = Assert.Throws<ArgumentException>(() => request.AddItem(Guid.NewGuid(), "Mouse", 1, reason));

        Assert.Equal("reason", exception.ParamName);
        Assert.Empty(request.Items);
    }

    [Fact]
    public void Constructor_WithEmptyOrderId_Throws()
    {
        var exception = Assert.Throws<ArgumentException>(() => new ReturnRequest(Guid.Empty));

        Assert.Equal("orderId", exception.ParamName);
    }
}
