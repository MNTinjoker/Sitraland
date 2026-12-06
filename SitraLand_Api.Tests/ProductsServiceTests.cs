using Microsoft.EntityFrameworkCore;
using SitraLand_Api.Data;
using SitraLand_Api.Models.CategoryModels;
using SitraLand_Api.Models.ProductsModels;
using SitraLand_Api.Services.Implementations;

namespace SitraLand_Api.Tests;

public class ProductsServiceTests
{
    private static ProductsService CreateService(TestDatabase database, FakeImageService? imageService = null)
    {
        return new ProductsService(imageService ?? new FakeImageService(), database.Context);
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
    public async Task SetProductActive_DeactivatesAndReactivatesWithoutDeletingProduct()
    {
        using var database = new TestDatabase();
        database.Context.Products.Add(CreateProduct(12, "Retained product", 2500, 7));
        await database.Context.SaveChangesAsync();
        var service = CreateService(database);

        var deactivated = await service.SetProductActive(12, false);
        var inactiveProduct = await database.Context.Products.AsNoTracking().SingleAsync(p => p.ProductId == 12);
        var activated = await service.SetProductActive(12, true);
        var activeProduct = await database.Context.Products.AsNoTracking().SingleAsync(p => p.ProductId == 12);

        Assert.Equal(200, deactivated.Code);
        Assert.False(inactiveProduct.IsActive);
        Assert.Equal(200, activated.Code);
        Assert.True(activeProduct.IsActive);
        Assert.Equal(7, activeProduct.Count);
    }

    [Fact]
    public async Task DeleteProduct_PermanentlyRemovesProductAndGalleryButPreservesOrderSnapshot()
    {
        using var database = new TestDatabase();
        database.Context.Products.Add(new Product
        {
            ProductId = 12,
            ProductName = "Historical product",
            ProductDescription = "Snapshot must remain",
            Price = 2500,
            Count = 7,
            IsActive = false,
            ImageFolderPath = "Products/main.png"
        });
        database.Context.ProductGallerys.Add(new ProductGallery
        {
            ProductId = 12,
            ImageFolderPath = new List<string> { "Products/main.png", "Products/extra.png" }
        });
        database.Context.Baskets.Add(new Basket
        {
            BasketId = 20,
            Name = "Test",
            LastName = "Customer",
            Address = "Test address",
            NationalCode = "0000000000",
            ProductId = new[] { 12 },
            Count = new[] { 1 },
            Mobile = "09120000000",
            Status = 0,
            Ostan = "Tehran",
            Titles = "Historical product",
            LastCount = new[] { 7 },
            BasketDate = "2026-12-04",
            TotalPrice = 2500,
            Items = new List<BasketItem>
            {
                new BasketItem
                {
                    BasketItemId = 30,
                    ProductId = 12,
                    ProductName = "Historical product",
                    Quantity = 1,
                    UnitPrice = 2500,
                    ImageFolderPath = "Products/main.png"
                }
            }
        });
        await database.Context.SaveChangesAsync();

        var result = await CreateService(database).DeleteProduct(12);

        Assert.Equal(200, result.Code);
        Assert.False(await database.Context.Products.AnyAsync(p => p.ProductId == 12));
        Assert.False(await database.Context.ProductGallerys.AnyAsync(g => g.ProductId == 12));
        var historicalItem = await database.Context.BasketItems.AsNoTracking().SingleAsync(i => i.BasketItemId == 30);
        Assert.Equal("Historical product", historicalItem.ProductName);
        Assert.Equal(2500, historicalItem.UnitPrice);
    }

    [Fact]
    public async Task DeleteProduct_DoesNotDeleteFilesOutsideFilesDirectory()
    {
        using var database = new TestDatabase();
        var outsideFileName = $"sitraland-outside-{Guid.NewGuid():N}.txt";
        await File.WriteAllTextAsync(outsideFileName, "must remain");
        try
        {
            database.Context.Products.Add(new Product
            {
                ProductId = 41,
                ProductName = "Path traversal test",
                ProductDescription = "Unsafe legacy image path",
                Price = 1000,
                Count = 1,
                IsActive = false,
                ImageFolderPath = Path.Combine("..", outsideFileName)
            });
            await database.Context.SaveChangesAsync();

            var result = await CreateService(database).DeleteProduct(41);

            Assert.Equal(200, result.Code);
            Assert.True(File.Exists(outsideFileName));
        }
        finally
        {
            if (File.Exists(outsideFileName))
            {
                File.Delete(outsideFileName);
            }
        }
    }

    [Fact]
    public async Task DeleteProductGalleryImage_PreservesFileWhenAnotherProductStillReferencesIt()
    {
        using var database = new TestDatabase();
        var sharedImagePath = $"Products/shared-{Guid.NewGuid():N}.png";
        var imageFilePath = Path.Combine("Files", sharedImagePath);
        Directory.CreateDirectory(Path.GetDirectoryName(imageFilePath)!);
        await File.WriteAllBytesAsync(imageFilePath, new byte[] { 1, 2, 3 });

        try
        {
            database.Context.Products.AddRange(
                new Product
                {
                    ProductId = 31,
                    ProductName = "First product",
                    ProductDescription = "First description",
                    Price = 1000,
                    Count = 2,
                    IsActive = true,
                    ImageFolderPath = sharedImagePath
                },
                new Product
                {
                    ProductId = 32,
                    ProductName = "Second product",
                    ProductDescription = "Second description",
                    Price = 1200,
                    Count = 3,
                    IsActive = true,
                    ImageFolderPath = sharedImagePath
                });
            database.Context.ProductGallerys.AddRange(
                new ProductGallery { ProductId = 31, ImageFolderPath = new List<string> { sharedImagePath, "Products/first-extra.png" } },
                new ProductGallery { ProductId = 32, ImageFolderPath = new List<string> { sharedImagePath } });
            await database.Context.SaveChangesAsync();

            var result = await CreateService(database).DeleteProductGalleryImage(31, sharedImagePath);

            var remainingProduct = await database.Context.Products.AsNoTracking().SingleAsync(p => p.ProductId == 32);
            Assert.Equal(200, result.Code);
            Assert.Equal(sharedImagePath, remainingProduct.ImageFolderPath);
            Assert.True(File.Exists(imageFilePath));
        }
        finally
        {
            if (File.Exists(imageFilePath))
            {
                File.Delete(imageFilePath);
            }
        }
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
    public async Task SaveProduct_DoesNotUploadImageWhenProductDoesNotExist()
    {
        using var database = new TestDatabase();
        var imageService = new FakeImageService();

        var result = await CreateService(database, imageService).SaveProduct(new SaveProductsDTO
        {
            EditOrNewId = 999,
            ProductName = "Missing product",
            ProductDescription = "Should not upload",
            Price = 1000,
            Count = 1,
            IsActive = true,
            Image = "aGVsbG8=",
            ImageName = "missing.png"
        });

        Assert.Equal(404, result.Code);
        Assert.Empty(imageService.SavedPaths);
        Assert.Empty(imageService.DeletedPaths);
    }

    [Fact]
    public async Task DeleteProduct_PreservesImageReferencedByHistoricalOrderSnapshot()
    {
        using var database = new TestDatabase();
        var imageService = new FakeImageService();
        database.Context.Products.Add(new Product
        {
            ProductId = 45,
            ProductName = "Ordered product",
            ProductDescription = "Snapshot image retained",
            Price = 1000,
            Count = 1,
            IsActive = false,
            ImageFolderPath = "Products/order-snapshot.png"
        });
        database.Context.Baskets.Add(new Basket
        {
            BasketId = 45,
            Name = "Customer",
            LastName = "Test",
            Address = "Test address",
            NationalCode = "0000000000",
            ProductId = new[] { 45 },
            Count = new[] { 1 },
            Mobile = "09120000000",
            Status = 0,
            Ostan = "Tehran",
            Titles = "Ordered product",
            LastCount = new[] { 1 },
            BasketDate = "2026-12-06",
            TotalPrice = 1000,
            Items = new List<BasketItem>
            {
                new BasketItem
                {
                    BasketItemId = 46,
                    ProductId = 45,
                    ProductName = "Ordered product",
                    Quantity = 1,
                    UnitPrice = 1000,
                    ImageFolderPath = "Products/order-snapshot.png"
                }
            }
        });
        await database.Context.SaveChangesAsync();

        var result = await CreateService(database, imageService).DeleteProduct(45);

        Assert.Equal(200, result.Code);
        Assert.Equal("Products/order-snapshot.png",
            (await database.Context.BasketItems.AsNoTracking().SingleAsync(item => item.BasketItemId == 46)).ImageFolderPath);
        Assert.DoesNotContain("Products/order-snapshot.png", imageService.DeletedPaths);
    }

    [Fact]
    public async Task SaveProduct_ClearsMainImageWhenRequestedWithoutChangingGallery()
    {
        using var database = new TestDatabase();
        database.Context.Products.Add(new Product
        {
            ProductId = 24,
            ProductName = "Old name",
            ProductDescription = "Old description",
            Price = 1200,
            Count = 5,
            IsActive = true,
            ImageFolderPath = "Products/main.png"
        });
        database.Context.ProductGallerys.Add(new ProductGallery
        {
            ProductId = 24,
            ImageFolderPath = new List<string> { "Products/main.png", "Products/extra.png" }
        });
        await database.Context.SaveChangesAsync();

        var result = await CreateService(database).SaveProduct(new SaveProductsDTO
        {
            EditOrNewId = 24,
            ProductName = "Updated name",
            ProductDescription = "Updated description",
            Price = 1500,
            Count = 8,
            IsActive = true,
            RemoveMainImage = true
        });

        var product = await database.Context.Products.AsNoTracking().SingleAsync(p => p.ProductId == 24);
        var gallery = await database.Context.ProductGallerys.AsNoTracking().SingleAsync(g => g.ProductId == 24);
        Assert.Equal(200, result.Code);
        Assert.Null(product.ImageFolderPath);
        Assert.Equal("Updated name", product.ProductName);
        Assert.Equal(new[] { "Products/main.png", "Products/extra.png" }, gallery.ImageFolderPath);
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
    public async Task GetCategory_SortsByPriceAscendingWithStableProductIdTieBreak()
    {
        using var database = new TestDatabase();
        database.Context.Products.AddRange(
            new Product { ProductId = 1, ProductName = "Expensive", ProductDescription = "desc", Price = 3000, Count = 2, IsActive = true },
            new Product { ProductId = 2, ProductName = "Cheapest", ProductDescription = "desc", Price = 1000, Count = 2, IsActive = true },
            new Product { ProductId = 3, ProductName = "Middle", ProductDescription = "desc", Price = 2000, Count = 2, IsActive = true },
            new Product { ProductId = 4, ProductName = "Same price, lower id", ProductDescription = "desc", Price = 2000, Count = 2, IsActive = true },
            new Product { ProductId = 5, ProductName = "Price on request", ProductDescription = "desc", Price = null, Count = 2, IsActive = true });
        await database.Context.SaveChangesAsync();

        var result = await CreateService(database).GetCategory(-1, sortField: "price", sortOrder: "asc");
        var ids = ((System.Collections.IEnumerable)result.Data!)
            .Cast<object>()
            .Select(product => (int)product.GetType().GetProperty("ProductId")!.GetValue(product)!)
            .ToArray();

        Assert.Equal(new[] { 2, 4, 3, 1, 5 }, ids);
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
