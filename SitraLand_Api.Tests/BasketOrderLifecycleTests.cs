using Microsoft.EntityFrameworkCore;
using SitraLand_Api.Data;
using SitraLand_Api.Models.BasketModels;
using SitraLand_Api.Services.Implementations;

namespace SitraLand_Api.Tests;

public class BasketOrderLifecycleTests
{
    private static Product Product(int id) => new()
    {
        ProductId = id,
        ProductName = "Lifecycle test product",
        ProductDescription = "Test",
        Price = 1000,
        Count = 5,
        IsActive = true
    };

    private static SaveBasketDTO Order(int productId, Guid? requestId = null) => new()
    {
        Name = "Test",
        LastName = "Customer",
        Address = "Test address",
        NationalCode = string.Empty,
        RequestId = requestId ?? Guid.NewGuid(),
        Count = new[] { 2 },
        ProductId = new[] { productId },
        Mobile = "09120000000",
        Ostan = "Test",
        Titles = "ignored client value",
        LastCount = new int?[1],
        BasketDate = "1405/01/01"
    };

    [Fact]
    public async Task CustomerOrderQueries_ReturnOnlyOrdersOwnedByAuthenticatedUser()
    {
        using var database = new TestDatabase();
        database.Context.Users.Add(new ApiUser { Id = "customer-a", UserName = "customer-a", NormalizedUserName = "CUSTOMER-A" });
        database.Context.Products.Add(Product(9));
        await database.Context.SaveChangesAsync();
        var service = new BasketService(database.Context);

        Assert.Equal(200, (await service.SaveBasket(Order(9), "customer-a")).Code);
        var basketCode = await database.Context.Baskets.Select(x => x.BasketCode).SingleAsync();

        var ownOrders = await service.GetCustomerOrders("customer-a");
        var otherOrders = await service.GetCustomerOrders("customer-b");
        var ownDetail = await service.GetCustomerBasket(basketCode!, "customer-a");
        var otherDetail = await service.GetCustomerBasket(basketCode!, "customer-b");

        Assert.Equal(1, ownOrders.TotalCount);
        Assert.Equal(0, otherOrders.TotalCount);
        Assert.Equal(200, ownDetail.Code);
        Assert.Equal(404, otherDetail.Code);
    }

    [Fact]
    public async Task GuestOrders_AreNotVisibleInCustomerHistory()
    {
        using var database = new TestDatabase();
        database.Context.Products.Add(Product(10));
        await database.Context.SaveChangesAsync();
        var service = new BasketService(database.Context);

        Assert.Equal(200, (await service.SaveBasket(Order(10))).Code);
        var orders = await service.GetCustomerOrders("any-customer");

        Assert.Equal(0, orders.TotalCount);
    }

    [Fact]
    public async Task UpdateBasket_ShippedOrderCannotBeCancelledOrRestoreReservedStock()
    {
        using var database = new TestDatabase();
        database.Context.Products.Add(Product(1));
        await database.Context.SaveChangesAsync();
        var service = new BasketService(database.Context);
        Assert.Equal(200, (await service.SaveBasket(Order(1))).Code);
        var basketId = await database.Context.Baskets.Select(x => x.BasketId).SingleAsync();

        var shipped = await service.UpdateBasket(basketId, new UpdateBasketDTO { Status = 1 });
        var cancel = await service.CancelBasket(basketId);

        Assert.Equal(200, shipped.Code);
        Assert.Equal(409, cancel.Code);
        Assert.Equal(1, await database.Context.Baskets.Select(x => x.Status).SingleAsync());
        Assert.Equal(3, await database.Context.Products.AsNoTracking().Select(x => x.Count).SingleAsync());
    }

    [Fact]
    public async Task SendOrderConfirm_OnlyTransitionsPendingOrderOnce()
    {
        using var database = new TestDatabase();
        database.Context.Products.Add(Product(2));
        await database.Context.SaveChangesAsync();
        var service = new BasketService(database.Context);
        Assert.Equal(200, (await service.SaveBasket(Order(2))).Code);
        var basketCode = await database.Context.Baskets.Select(x => x.BasketCode).SingleAsync();

        var firstConfirmation = await service.SendOrderConfirm(basketCode!);
        var repeatedConfirmation = await service.SendOrderConfirm(basketCode!);

        Assert.Equal(200, firstConfirmation.Code);
        Assert.Equal(404, repeatedConfirmation.Code);
        Assert.Equal(1, await database.Context.Baskets.Select(x => x.Status).SingleAsync());
        Assert.Equal(3, await database.Context.Products.AsNoTracking().Select(x => x.Count).SingleAsync());
    }

    [Fact]
    public async Task UpdateBasket_RejectsUnsupportedStatusWithoutChangingPendingOrder()
    {
        using var database = new TestDatabase();
        database.Context.Products.Add(Product(3));
        await database.Context.SaveChangesAsync();
        var service = new BasketService(database.Context);
        Assert.Equal(200, (await service.SaveBasket(Order(3))).Code);
        var basketId = await database.Context.Baskets.Select(x => x.BasketId).SingleAsync();

        var result = await service.UpdateBasket(basketId, new UpdateBasketDTO { Status = 7 });

        Assert.Equal(400, result.Code);
        Assert.Equal(0, await database.Context.Baskets.Select(x => x.Status).SingleAsync());
        Assert.Equal(3, await database.Context.Products.AsNoTracking().Select(x => x.Count).SingleAsync());
    }
}
