using Microsoft.EntityFrameworkCore;
using SitraLand_Api.Data;
using SitraLand_Api.Models.CategoryModels;
using SitraLand_Api.Models.ProductsModels;
using SitraLand_Api.Services.Implementations;

namespace SitraLand_Api.Tests;

public class ProductsServiceTests
{
    private static ProductsService CreateService(TestDatabase database)
    {
        return new ProductsService(new FakeImageService(), database.Context);
    }

    private static Product CreateProduct(int id, string name, int price, int count, int? categoryId = null)
    {
        return new Product
        {
            ProductId = id,
            ProductName = name,
            ProductDescription = name + " description",
            Price = price,
            Count = count,
            IsActive = true,
            CategoryId = categoryId
        };
    }

    [Fact]
    public async Task DeleteCategory_RefusesWhenCategoryHasProducts()
    {
        using var database = new TestDatabase();
        database.Context.Categories.Add(new Category { CategoryId = 5, CategoryTitle = "Books" });
        database.Context.Products.Add(CreateProduct(1, "Book", 1000, 3, 5));
        await database.Context.SaveChangesAsync();

        var service = CreateService(database);

        var result = await service.DeleteCategory(5);

        Assert.Equal(409, result.Code);
        Assert.True(await database.Context.Categories.AnyAsync(c => c.CategoryId == 5));
    }

    [Fact]
    public async Task DeleteCategory_RemovesEmptyCategory()
    {
        using var database = new TestDatabase();
        database.Context.Categories.Add(new Category { CategoryId = 5, CategoryTitle = "Books" });
        await database.Context.SaveChangesAsync();

        var service = CreateService(database);

        var result = await service.DeleteCategory(5);

        Assert.Equal(200, result.Code);
        Assert.False(await database.Context.Categories.AnyAsync(c => c.CategoryId == 5));
    }

    [Fact]
    public async Task GetProducts_ReturnsRequestedPageAndTotalCount()
    {
        using var database = new TestDatabase();
        for (var i = 1; i <= 15; i++)
        {
            database.Context.Products.Add(CreateProduct(i, "Product " + i, i * 100, i));
        }
        await database.Context.SaveChangesAsync();

        var service = CreateService(database);

        var result = await service.GetProducts(page: 2, pageSize: 10);

        Assert.Equal(15, result.TotalCount);
        Assert.Equal(5, ((System.Collections.IEnumerable)result.Data!).Cast<object>().Count());
    }

    [Fact]
    public async Task GetProducts_FiltersBySearchTerm()
    {
        using var database = new TestDatabase();
        database.Context.Products.AddRange(
            CreateProduct(1, "Laptop", 1000, 1),
            CreateProduct(2, "Phone", 2000, 1));
        await database.Context.SaveChangesAsync();

        var service = CreateService(database);

        var result = await service.GetProducts(page: 1, pageSize: 10, search: "Lap");

        Assert.Equal(1, result.TotalCount);
    }

    [Fact]
    public async Task DeleteProduct_DeactivatesInsteadOfRemovingHistoricalProductData()
    {
        using var database = new TestDatabase();
        database.Context.Products.Add(CreateProduct(12, "Historical product", 2500, 7));
        await database.Context.SaveChangesAsync();

        var service = CreateService(database);

        var result = await service.DeleteProduct(12);

        // ExecuteUpdate bypasses EF's change tracker, so reload the persisted row
        // without reusing the already-tracked entity created by the test setup.
        var retainedProduct = await database.Context.Products.AsNoTracking()
            .SingleAsync(p => p.ProductId == 12);
        Assert.Equal(200, result.Code);
        Assert.False(retainedProduct.IsActive);
        Assert.Equal(7, retainedProduct.Count);
    }

    [Fact]
    public async Task GetProduct_ReturnsListShapedDataForTheFrontendContract()
    {
        using var database = new TestDatabase();
        database.Context.Products.Add(CreateProduct(7, "Laptop", 1000, 4));
        await database.Context.SaveChangesAsync();

        var service = CreateService(database);

        var result = await service.GetProduct(7);

        Assert.Single(((System.Collections.IEnumerable)result.Data!).Cast<object>());
    }

    [Fact]
    public async Task GetProductForAdmin_ReturnsInactiveProductsForReactivation()
    {
        using var database = new TestDatabase();
        database.Context.Products.Add(new Product
        {
            ProductId = 8,
            ProductName = "Inactive product",
            ProductDescription = "Inactive description",
            Price = 1500,
            Count = 2,
            IsActive = false
        });
        await database.Context.SaveChangesAsync();

        var service = CreateService(database);

        var publicResult = await service.GetProduct(8);
        var adminResult = await service.GetProductForAdmin(8);

        Assert.Empty(((System.Collections.IEnumerable)publicResult.Data!).Cast<object>());
        Assert.Single(((System.Collections.IEnumerable)adminResult.Data!).Cast<object>());
    }

    [Fact]
    public async Task SaveProduct_AcceptsIcoMainImageWhenImageServiceSupportsIt()
    {
        using var database = new TestDatabase();
        var service = CreateService(database);

        var result = await service.SaveProduct(new SaveProductsDTO
        {
            EditOrNewId = -1,
            ProductName = "Icon product",
            ProductDescription = "Product with ICO image",
            Price = 1000,
            Count = 2,
            IsActive = true,
            Image = "aGVsbG8=",
            ImageName = "product.ico"
        });

        var product = await database.Context.Products.AsNoTracking().SingleAsync();
        Assert.Equal(200, result.Code);
        Assert.Equal("Products/fake.ico", product.ImageFolderPath);
    }

    [Fact]
    public async Task SaveProduct_AllowsCreatingProductWithoutPrice()
    {
        using var database = new TestDatabase();
        var result = await CreateService(database).SaveProduct(new SaveProductsDTO
        {
            EditOrNewId = -1,
            ProductName = "Price on request",
            ProductDescription = "Product with quote-based pricing",
            Price = null,
            Count = 3,
            IsActive = true
        });

        var product = await database.Context.Products.AsNoTracking().SingleAsync();
        Assert.Equal(200, result.Code);
        Assert.Null(product.Price);
    }

    [Fact]
    public async Task SaveCategory_CreatesAndUpdatesRows()
    {
        using var database = new TestDatabase();
        var service = CreateService(database);

        var created = await service.SaveCategory(new SaveCategoryDTO { EditOrNewId = -1, CategoryTitle = "Books" });
        Assert.Equal(200, created.Code);

        var category = await database.Context.Categories.SingleAsync();
        var updated = await service.SaveCategory(new SaveCategoryDTO { EditOrNewId = category.CategoryId!.Value, CategoryTitle = "Novels" });
        Assert.Equal("Updated", updated.Message);

        var reloaded = await database.Context.Categories.AsNoTracking().SingleAsync();
        Assert.Equal("Novels", reloaded.CategoryTitle);
    }

    [Fact]
    public async Task GetCategory_ExcludesInactiveProducts()
    {
        using var database = new TestDatabase();
        database.Context.Products.AddRange(
            CreateProduct(1, "Visible", 1000, 5),
            new Product { ProductId = 2, ProductName = "Hidden", ProductDescription = "desc", Price = 1000, Count = 5, IsActive = false });
        await database.Context.SaveChangesAsync();

        var result = await CreateService(database).GetCategory(-1);
        Assert.Equal(1, result.TotalCount);
    }

    [Fact]
    public async Task GetProduct_DoesNotReturnInactiveProducts()
    {
        using var database = new TestDatabase();
        database.Context.Products.Add(new Product { ProductId = 2, ProductName = "Hidden", ProductDescription = "desc", Price = 1000, Count = 5, IsActive = false });
        await database.Context.SaveChangesAsync();

        var result = await CreateService(database).GetProduct(2);
        Assert.Empty(((System.Collections.IEnumerable)result.Data!).Cast<object>());
    }
}
