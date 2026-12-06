using System.Xml.Linq;
using Microsoft.AspNetCore.Mvc;
using SitraLand_Api.Controllers;
using SitraLand_Api.Data;

namespace SitraLand_Api.Tests;

public class SitemapControllerTests
{
    [Fact]
    public async Task Get_IncludesStaticPagesAndOnlyActiveProductsAndTheirCategories()
    {
        using var database = new TestDatabase();
        database.Context.Categories.AddRange(
            new Category { CategoryId = 4, CategoryTitle = "Active category" },
            new Category { CategoryId = 5, CategoryTitle = "Inactive-only category" },
            new Category { CategoryId = 6, CategoryTitle = "Empty category" });
        database.Context.Products.AddRange(
            new Product { ProductId = 101, ProductName = "Active product", ProductDescription = "", IsActive = true, Count = 2, CategoryId = 4 },
            new Product { ProductId = 102, ProductName = "Inactive product", ProductDescription = "", IsActive = false, Count = 0, CategoryId = 5 },
            new Product { ProductId = 103, ProductName = "Uncategorized active product", ProductDescription = "", IsActive = true, Count = 1 });
        await database.Context.SaveChangesAsync();

        var controller = new SitemapController(database.Context);
        var action = await controller.Get();

        var content = Assert.IsType<ContentResult>(action);
        Assert.StartsWith("application/xml", content.ContentType);
        var document = XDocument.Parse(content.Content!);
        XNamespace sitemap = "http://www.sitemaps.org/schemas/sitemap/0.9";
        var locations = document.Descendants(sitemap + "loc").Select(node => node.Value).ToHashSet();

        Assert.Contains("https://www.sitraland.com/", locations);
        Assert.Contains("https://www.sitraland.com/product-cartegory", locations);
        Assert.Contains("https://www.sitraland.com/about-site", locations);
        Assert.Contains("https://www.sitraland.com/product-cartegory/4", locations);
        Assert.Contains("https://www.sitraland.com/product-detail/101", locations);
        Assert.Contains("https://www.sitraland.com/product-detail/103", locations);
        Assert.DoesNotContain("https://www.sitraland.com/product-cartegory/5", locations);
        Assert.DoesNotContain("https://www.sitraland.com/product-cartegory/6", locations);
        Assert.DoesNotContain("https://www.sitraland.com/product-detail/102", locations);
    }
}
