using Microsoft.EntityFrameworkCore;
using SitraLand_Api.Data;
using SitraLand_Api.Models.BasketModels;
using SitraLand_Api.Services.Implementations;

namespace SitraLand_Api.Tests;

public class BasketServiceTests
{
    private static SaveBasketDTO CreateModel(int[] productIds, int[] counts, string nationalCode = "0123456789")
    {
        return new SaveBasketDTO
        {
            Name = "Ali",
            LastName = "Rezaei",
            Address = "Tehran",
            NationalCode = nationalCode,
            RequestId = Guid.NewGuid(),
            Count = counts,
            ProductId = productIds,
            Mobile = "09120000000",
            Status = 0,
            Ostan = "Tehran",
            Titles = "client-supplied titles",
            LastCount = new int?[counts.Length],
            BasketDate = "1403/01/01",
            TotalPrice = 999_999
        };
    }

    private static Product CreateProduct(int id, string name, int price, int count, string? imageFolderPath = null)
    {
        return new Product
        {
            ProductId = id,
            ProductName = name,
            ProductDescription = "desc",
            Price = price,
            Count = count,
            IsActive = true,
            ImageFolderPath = imageFolderPath
        };
    }

    [Fact]
    public async Task SaveBasket_CalculatesPriceTitlesAndRemainingStockOnTheServer()
    {
        using var database = new TestDatabase();
        database.Context.Products.AddRange(
            CreateProduct(1, "Product A", 1000, 10, "shop/product-a.jpg"),
            CreateProduct(2, "Product B", 2500, 5));
        await database.Context.SaveChangesAsync();

        var service = new BasketService(database.Context);

        var result = await service.SaveBasket(CreateModel(new[] { 1, 2 }, new[] { 3, 2 }, "0123456789"));

        Assert.Equal(200, result.Code);
        Assert.Equal(8000L, result.Data);
        Assert.Matches(@"^\d{6}$", result.Message);

        var basket = await database.Context.Baskets.SingleAsync();
        Assert.Equal(8000L, basket.TotalPrice);
        Assert.Equal("0123456789", basket.NationalCode);
        Assert.Equal("Product A,Product B", basket.Titles);
        Assert.Equal(new[] { 7, 3 }, basket.LastCount);
        Assert.Equal(new[] { 3, 2 }, basket.Count);
        Assert.Equal(0, basket.Status);
        Assert.Equal(2, basket.Items.Count);
        Assert.Equal(1000, basket.Items.OrderBy(x => x.ProductId).First().UnitPrice);
        Assert.Equal("shop/product-a.jpg", basket.Items.OrderBy(x => x.ProductId).First().ImageFolderPath);

        // ExecuteUpdateAsync bypasses the change tracker, so read the persisted values back.
        database.Context.ChangeTracker.Clear();
        var products = await database.Context.Products.AsNoTracking().OrderBy(p => p.ProductId).ToListAsync();
        Assert.Equal(7, products[0].Count);
        Assert.Equal(3, products[1].Count);
    }


    [Fact]
    public async Task SaveBasket_AllowsMissingNationalCodeAndStoresEmptySnapshot()
    {
        using var database = new TestDatabase();
        database.Context.Products.Add(CreateProduct(1, "Product A", 1000, 5));
        await database.Context.SaveChangesAsync();

        var model = CreateModel(new[] { 1 }, new[] { 1 });
        model.NationalCode = null;

        var result = await new BasketService(database.Context).SaveBasket(model);

        Assert.Equal(200, result.Code);
        var basket = await database.Context.Baskets.SingleAsync();
        Assert.Equal(string.Empty, basket.NationalCode);
    }

    [Fact]
    public async Task SaveBasket_AllowsProductsWithoutPriceAndReservesStock()
    {
        using var database = new TestDatabase();
        database.Context.Products.Add(new Product
        {
            ProductId = 1,
            ProductName = "Price on request",
            ProductDescription = "desc",
            Price = null,
            Count = 5,
            IsActive = true
        });
        await database.Context.SaveChangesAsync();

        var result = await new BasketService(database.Context).SaveBasket(CreateModel(new[] { 1 }, new[] { 2 }));

        Assert.Equal(200, result.Code);
        Assert.Equal(0L, result.Data);
        var basket = await database.Context.Baskets.Include(x => x.Items).SingleAsync();
        Assert.Equal(0L, basket.TotalPrice);
        Assert.Null(Assert.Single(basket.Items).UnitPrice);
        Assert.Equal(3, await database.Context.Products.Select(p => p.Count).SingleAsync());
    }

    [Fact]
    public async Task SaveBasket_MixedPricedAndUnpricedItemsKeepsFinalTotalAsUnknown()
    {
        using var database = new TestDatabase();
        database.Context.Products.AddRange(
            CreateProduct(1, "Priced item", 1200, 4),
            new Product
            {
                ProductId = 2,
                ProductName = "Price on request",
                ProductDescription = "desc",
                Price = null,
                Count = 3,
                IsActive = true
            });
        await database.Context.SaveChangesAsync();

        var result = await new BasketService(database.Context).SaveBasket(
            CreateModel(new[] { 1, 2 }, new[] { 1, 2 }));

        Assert.Equal(200, result.Code);
        Assert.Equal(0L, result.Data);
        var basket = await database.Context.Baskets.Include(x => x.Items).SingleAsync();
        Assert.Equal(0L, basket.TotalPrice);
        Assert.Equal(1200, basket.Items.Single(x => x.ProductId == 1).UnitPrice);
        Assert.Null(basket.Items.Single(x => x.ProductId == 2).UnitPrice);
        var stock = await database.Context.Products.AsNoTracking().OrderBy(x => x.ProductId).Select(x => x.Count).ToListAsync();
        Assert.Equal(new[] { 3, 1 }, stock);
    }

    [Fact]
    public async Task SaveBasket_RejectsTotalPriceOverflowBeforeChangingInventory()
    {
        using var database = new TestDatabase();
        database.Context.Products.AddRange(
            CreateProduct(1, "Product A", int.MaxValue, int.MaxValue),
            CreateProduct(2, "Product B", int.MaxValue, int.MaxValue),
            CreateProduct(3, "Product C", int.MaxValue, int.MaxValue));
        await database.Context.SaveChangesAsync();

        var model = CreateModel(
            new[] { 1, 2, 3 },
            new[] { int.MaxValue, int.MaxValue, int.MaxValue });

        var result = await new BasketService(database.Context).SaveBasket(model);

        Assert.Equal(400, result.Code);
        Assert.Contains("supported amount", result.Message);
        Assert.Empty(await database.Context.Baskets.ToListAsync());

        var stock = await database.Context.Products.AsNoTracking()
            .OrderBy(p => p.ProductId)
            .Select(p => p.Count)
            .ToListAsync();
        Assert.Equal(new[] { int.MaxValue, int.MaxValue, int.MaxValue }, stock);
    }

    [Fact]
    public async Task SaveBasket_RetryWithSameRequestIdReturnsOriginalOrderWithoutReducingStockAgain()
    {
        using var database = new TestDatabase();
        database.Context.Products.Add(CreateProduct(1, "Product A", 1000, 5));
        await database.Context.SaveChangesAsync();

        var requestId = Guid.NewGuid();
        var firstRequest = CreateModel(new[] { 1 }, new[] { 2 });
        firstRequest.RequestId = requestId;
        var retryRequest = CreateModel(new[] { 1 }, new[] { 2 });
        retryRequest.RequestId = requestId;
        var service = new BasketService(database.Context);

        var first = await service.SaveBasket(firstRequest);
        var retry = await service.SaveBasket(retryRequest);

        Assert.Equal(200, first.Code);
        Assert.Equal(200, retry.Code);
        Assert.Equal(first.Message, retry.Message);
        Assert.Equal(first.Data, retry.Data);
        Assert.Single(await database.Context.Baskets.ToListAsync());
        Assert.Equal(3, await database.Context.Products.Select(p => p.Count).SingleAsync());
    }

    [Fact]
    public async Task SaveBasket_RejectsReusingRequestIdForDifferentOrder()
    {
        using var database = new TestDatabase();
        database.Context.Products.AddRange(
            CreateProduct(1, "Product A", 1000, 5),
            CreateProduct(2, "Product B", 2000, 5));
        await database.Context.SaveChangesAsync();

        var requestId = Guid.NewGuid();
        var firstRequest = CreateModel(new[] { 1 }, new[] { 1 });
        firstRequest.RequestId = requestId;
        var changedRequest = CreateModel(new[] { 2 }, new[] { 1 });
        changedRequest.RequestId = requestId;
        var service = new BasketService(database.Context);

        Assert.Equal(200, (await service.SaveBasket(firstRequest)).Code);
        var duplicate = await service.SaveBasket(changedRequest);

        Assert.Equal(409, duplicate.Code);
        Assert.Single(await database.Context.Baskets.ToListAsync());
        var stock = await database.Context.Products.AsNoTracking().OrderBy(p => p.ProductId).Select(p => p.Count).ToListAsync();
        Assert.Equal(new[] { 4, 5 }, stock);
    }

    [Fact]
    public async Task SaveBasket_RejectsEmptyRequestId()
    {
        using var database = new TestDatabase();
        var model = CreateModel(new[] { 1 }, new[] { 1 });
        model.RequestId = Guid.Empty;

        var result = await new BasketService(database.Context).SaveBasket(model);

        Assert.Equal(400, result.Code);
        Assert.Empty(await database.Context.Baskets.ToListAsync());
    }

    [Fact]
    public async Task SaveBasket_RejectsQuantityAboveStockWithoutChangingAnything()
    {
        using var database = new TestDatabase();
        database.Context.Products.Add(CreateProduct(1, "Product A", 1000, 2));
        await database.Context.SaveChangesAsync();

        var service = new BasketService(database.Context);

        var result = await service.SaveBasket(CreateModel(new[] { 1 }, new[] { 3 }));

        Assert.Equal(409, result.Code);
        Assert.Empty(database.Context.Baskets);
        Assert.Equal(2, (await database.Context.Products.SingleAsync()).Count);
    }

    [Fact]
    public async Task SaveBasket_RejectsUnknownProducts()
    {
        using var database = new TestDatabase();
        database.Context.Products.Add(CreateProduct(1, "Product A", 1000, 10));
        await database.Context.SaveChangesAsync();

        var service = new BasketService(database.Context);

        var result = await service.SaveBasket(CreateModel(new[] { 1, 99 }, new[] { 1, 1 }));

        Assert.Equal(400, result.Code);
        Assert.Empty(database.Context.Baskets);
        Assert.Equal(10, (await database.Context.Products.SingleAsync()).Count);
    }

    [Theory]
    [InlineData(new[] { 1, 2 }, new[] { 1 })]
    [InlineData(new int[0], new int[0])]
    public async Task SaveBasket_RejectsInvalidArrays(int[] productIds, int[] counts)
    {
        using var database = new TestDatabase();
        var service = new BasketService(database.Context);

        var result = await service.SaveBasket(CreateModel(productIds, counts));

        Assert.Equal(400, result.Code);
        Assert.Empty(database.Context.Baskets);
    }

    [Fact]
    public async Task SaveBasket_RejectsDuplicateProducts()
    {
        using var database = new TestDatabase();
        database.Context.Products.Add(CreateProduct(1, "Product A", 1000, 10));
        await database.Context.SaveChangesAsync();

        var service = new BasketService(database.Context);

        var result = await service.SaveBasket(CreateModel(new[] { 1, 1 }, new[] { 1, 1 }));

        Assert.Equal(400, result.Code);
        Assert.Empty(database.Context.Baskets);
    }

    [Fact]
    public async Task SaveBasket_RejectsNonPositiveQuantity()
    {
        using var database = new TestDatabase();
        database.Context.Products.Add(CreateProduct(1, "Product A", 1000, 10));
        await database.Context.SaveChangesAsync();

        var service = new BasketService(database.Context);

        var result = await service.SaveBasket(CreateModel(new[] { 1 }, new[] { 0 }));

        Assert.Equal(400, result.Code);
        Assert.Equal(10, (await database.Context.Products.SingleAsync()).Count);
    }

    [Fact]
    public async Task GetBasketProducts_KeepsRequestOrderAndShape()
    {
        using var database = new TestDatabase();
        database.Context.Products.AddRange(
            CreateProduct(1, "Product A", 1000, 10),
            CreateProduct(2, "Product B", 2000, 10));
        await database.Context.SaveChangesAsync();

        var service = new BasketService(database.Context);

        var result = await service.GetBasketProducts(new[] { 2, 99, 1 });

        Assert.Equal(3, result.Count);
        Assert.Single((System.Collections.IEnumerable)result[0]);
        Assert.Empty((System.Collections.IEnumerable)result[1]!);
        Assert.Single((System.Collections.IEnumerable)result[2]);
    }

    [Fact]
    public async Task GetAllBasket_ReturnsPagedDataAndTotalCount()
    {
        using var database = new TestDatabase();
        for (var i = 0; i < 3; i++)
        {
            database.Context.Baskets.Add(new Basket
            {
                Name = "Name",
                LastName = "Last",
                Address = "Address",
                NationalCode = "0000000001",
                Count = new[] { 1 },
                ProductId = new[] { 1 },
                Mobile = "09120000000",
                Status = i % 2,
                BasketCode = (100000 + i).ToString(),
                Ostan = "Tehran",
                Titles = "Product",
                LastCount = new[] { 1 },
                BasketDate = "1403/01/01",
                TotalPrice = 1000
            });
        }
        await database.Context.SaveChangesAsync();

        var service = new BasketService(database.Context);

        var page = await service.GetAllBasket(page: 2, pageSize: 2, status: null, search: null);
        Assert.Equal(3, page.TotalCount);
        Assert.Single((System.Collections.IEnumerable)page.Data);

        var unshipped = await service.GetAllBasket(page: 1, pageSize: 10, status: 0, search: null);
        Assert.Equal(2, unshipped.TotalCount);
    }
    [Fact]
    public async Task SaveBasket_RejectsInactiveProducts()
    {
        using var database = new TestDatabase();
        var hidden = CreateProduct(1, "Hidden", 1000, 5);
        hidden.IsActive = false;
        database.Context.Products.Add(hidden);
        await database.Context.SaveChangesAsync();

        var result = await new BasketService(database.Context).SaveBasket(CreateModel(new[] { 1 }, new[] { 1 }));

        Assert.Equal(409, result.Code);
        Assert.Empty(database.Context.Baskets);
        Assert.Equal(5, await database.Context.Products.Select(p => p.Count).SingleAsync());
    }

    [Fact]
    public async Task CancelBasket_RestoresStockExactlyOnce()
    {
        using var database = new TestDatabase();
        database.Context.Products.Add(CreateProduct(1, "Product A", 1000, 5));
        await database.Context.SaveChangesAsync();
        var service = new BasketService(database.Context);
        await service.SaveBasket(CreateModel(new[] { 1 }, new[] { 2 }));
        var basketId = await database.Context.Baskets.Select(b => b.BasketId).SingleAsync();

        var cancelled = await service.CancelBasket(basketId);
        Assert.Equal(200, cancelled.Code);
        Assert.Equal(5, await database.Context.Products.Select(p => p.Count).SingleAsync());

        var repeated = await service.CancelBasket(basketId);
        Assert.Equal(409, repeated.Code);
        Assert.Equal(5, await database.Context.Products.Select(p => p.Count).SingleAsync());
    }

    [Fact]
    public async Task DeleteBasket_CancelsPendingOrderButRetainsHistoryAndRejectsShippedOrder()
    {
        using var database = new TestDatabase();
        database.Context.Products.AddRange(CreateProduct(1, "Pending", 1000, 5), CreateProduct(2, "Shipped", 1000, 5));
        await database.Context.SaveChangesAsync();
        var service = new BasketService(database.Context);
        await service.SaveBasket(CreateModel(new[] { 1 }, new[] { 2 }));
        var pendingId = await database.Context.Baskets.OrderBy(b => b.BasketId).Select(b => b.BasketId).FirstAsync();
        await service.SaveBasket(CreateModel(new[] { 2 }, new[] { 2 }));
        var shippedCode = await database.Context.Baskets.OrderByDescending(b => b.BasketId).Select(b => b.BasketCode).FirstAsync();
        await service.SendOrderConfirm(shippedCode!);
        var shippedId = await database.Context.Baskets.OrderByDescending(b => b.BasketId).Select(b => b.BasketId).FirstAsync();

        Assert.Equal(200, (await service.DeleteBasket(pendingId)).Code);
        Assert.Equal(409, (await service.DeleteBasket(shippedId)).Code);

        var orders = await database.Context.Baskets.AsNoTracking().OrderBy(b => b.BasketId).ToListAsync();
        Assert.Equal(2, orders.Count);
        Assert.Equal(2, orders[0].Status);
        Assert.Equal(1, orders[1].Status);

        var stock = await database.Context.Products.AsNoTracking().OrderBy(p => p.ProductId).Select(p => p.Count).ToListAsync();
        Assert.Equal(new[] { 5, 3 }, stock);
    }

    [Fact]
    public async Task CancelledOrder_RetryWithOriginalRequestIdDoesNotCreateAnotherOrder()
    {
        using var database = new TestDatabase();
        database.Context.Products.Add(CreateProduct(1, "Product A", 1000, 5));
        await database.Context.SaveChangesAsync();

        var model = CreateModel(new[] { 1 }, new[] { 2 });
        var service = new BasketService(database.Context);
        var first = await service.SaveBasket(model);
        var basketId = await database.Context.Baskets.Select(b => b.BasketId).SingleAsync();
        Assert.Equal(200, (await service.CancelBasket(basketId)).Code);

        var retry = await service.SaveBasket(model);

        Assert.Equal(200, retry.Code);
        Assert.Equal(first.Message, retry.Message);
        Assert.Single(await database.Context.Baskets.ToListAsync());
        Assert.Equal(5, await database.Context.Products.AsNoTracking().Select(p => p.Count).SingleAsync());
    }

}
