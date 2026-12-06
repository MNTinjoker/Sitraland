using System.Globalization;
using System.Text;
using System.Xml.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SitraLand_Api.Data;

namespace SitraLand_Api.Controllers
{
    [ApiController]
    [Route("")]
    public sealed class SitemapController : ControllerBase
    {
        private const string SiteUrl = "https://www.sitraland.com";
        private static readonly XNamespace SitemapNamespace = "http://www.sitemaps.org/schemas/sitemap/0.9";
        private readonly DatabaseContext _databaseContext;

        public SitemapController(DatabaseContext databaseContext)
        {
            _databaseContext = databaseContext;
        }

        [HttpGet("sitemap.xml")]
        [ResponseCache(Duration = 300, Location = ResponseCacheLocation.Any)]
        public async Task<IActionResult> Get()
        {
            var activeProductIds = await _databaseContext.Products
                .AsNoTracking()
                .Where(product => product.IsActive)
                .OrderBy(product => product.ProductId)
                .Select(product => product.ProductId)
                .ToListAsync();

            var activeCategoryIds = await _databaseContext.Categories
                .AsNoTracking()
                .Where(category =>
                    category.CategoryId.HasValue &&
                    category.CategoryId.Value > 0 &&
                    _databaseContext.Products.Any(product =>
                        product.IsActive && product.CategoryId == category.CategoryId))
                .OrderBy(category => category.CategoryId)
                .Select(category => category.CategoryId!.Value)
                .ToListAsync();

            var urls = new List<XElement>
            {
                CreateUrl("/", "daily", 1.0),
                CreateUrl("/product-cartegory", "daily", 0.9),
                CreateUrl("/about-site", "monthly", 0.5)
            };

            urls.AddRange(activeCategoryIds.Select(categoryId =>
                CreateUrl($"/product-cartegory/{categoryId}", "weekly", 0.8)));

            urls.AddRange(activeProductIds.Select(productId =>
                CreateUrl($"/product-detail/{productId}", "weekly", 0.7)));

            var document = new XDocument(
                new XDeclaration("1.0", "UTF-8", null),
                new XElement(SitemapNamespace + "urlset", urls));

            return Content(document.ToString(SaveOptions.DisableFormatting), "application/xml", Encoding.UTF8);
        }

        private static XElement CreateUrl(string path, string changeFrequency, double priority)
        {
            return new XElement(SitemapNamespace + "url",
                new XElement(SitemapNamespace + "loc", SiteUrl + path),
                new XElement(SitemapNamespace + "changefreq", changeFrequency),
                new XElement(SitemapNamespace + "priority", priority.ToString("0.0", CultureInfo.InvariantCulture)));
        }
    }
}
