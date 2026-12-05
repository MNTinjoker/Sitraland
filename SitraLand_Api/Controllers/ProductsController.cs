using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SitraLand_Api.Models.CategoryModels;
using SitraLand_Api.Models.ProductGallery;
using SitraLand_Api.Models.ProductsModels;
using SitraLand_Api.Services.Interfaces;

namespace SitraLand_Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductsController : ControllerBase
    {
        private const long MaxUploadRequestBytes = 25 * 1024 * 1024;

        private readonly IProductsService _productsService;

        public ProductsController(IProductsService productsService)
        {
            _productsService = productsService;
        }

        [HttpGet("getProducts")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetProducts(int page = 1, int pageSize = 10, string? search = null, string? sortField = null, string? sortOrder = null)
        {
            var result = await _productsService.GetProducts(page, pageSize, search, sortField, sortOrder);

            return Ok(result);
        }

        [HttpGet("getProduct/{productId}")]
        public async Task<IActionResult> GetProduct(int productId)
        {
            var result = await _productsService.GetProduct(productId);
            return Ok(result);
        }

        [HttpGet("getProductForAdmin/{productId}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetProductForAdmin(int productId)
        {
            var result = await _productsService.GetProductForAdmin(productId);
            return Ok(result);
        }

        [HttpPost("saveProduct")]
        [Authorize(Roles = "Admin")]
        [RequestSizeLimit(MaxUploadRequestBytes)]
        public async Task<IActionResult> SaveProduct(SaveProductsDTO model)
        {
            try
            {
                var result = await _productsService.SaveProduct(model);
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("deactivateProduct/{productId}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeactivateProduct(int productId)
        {
            var result = await _productsService.SetProductActive(productId, false);
            return StatusCode(result.Code, result);
        }

        [HttpPost("activateProduct/{productId}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ActivateProduct(int productId)
        {
            var result = await _productsService.SetProductActive(productId, true);
            return StatusCode(result.Code, result);
        }

        // POST compatibility route for hosting environments (such as IIS/WebDAV) that block DELETE verbs.
        [HttpPost("deleteProduct/{productId}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteProductPost(int productId)
        {
            var result = await _productsService.DeleteProduct(productId);
            return StatusCode(result.Code, result);
        }

        [HttpDelete("deleteProduct/{productId}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteProduct(int productId)
        {
            var result = await _productsService.DeleteProduct(productId);
            return StatusCode(result.Code, result);
        }

        [HttpGet("getCategories")]
        public async Task<IActionResult> GetCategories()
        {
            var result = await _productsService.GetCategories();

            return Ok(result);
        }

        [HttpGet("getCategory/{categoryId}")]
        public async Task<IActionResult> GetCategory(int categoryId, int page = 1, int pageSize = 16, string? search = null, string? sortField = null, string? sortOrder = null)
        {
            var result = await _productsService.GetCategory(categoryId, page, pageSize, search, sortField, sortOrder);
            return Ok(result);
        }

        [HttpPost("saveCategory")]
        [Authorize(Roles = "Admin")]
        [RequestSizeLimit(MaxUploadRequestBytes)]
        public async Task<IActionResult> SaveCategory(SaveCategoryDTO model)
        {
            try
            {
                var result = await _productsService.SaveCategory(model);
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpDelete("deleteCategory/{categoryId}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteCategory(int categoryId)
        {
            var result = await _productsService.DeleteCategory(categoryId);

            return Ok(result);
        }

        [HttpPost("saveProductGallery")]
        [Authorize(Roles = "Admin")]
        [RequestSizeLimit(MaxUploadRequestBytes)]
        public async Task<IActionResult> SaveProductGallery(SaveProductGalleryDTO model)
        {
            try
            {
                var result = await _productsService.SaveProductGallery(model);
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("getProductGallery/{productId}")]
        public async Task<IActionResult> GetProductGallery(int productId)
        {
            var result = await _productsService.GetProductGallery(productId);

            return Ok(result);
        }

        [HttpPost("deleteProductGalleryImage")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteProductGalleryImage(ProductGalleryImageRequestDTO model)
        {
            var result = await _productsService.DeleteProductGalleryImage(model.ProductId, model.ImagePath);

            return Ok(result);
        }

        [HttpPost("setMainGalleryImage")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> SetMainGalleryImage(ProductGalleryImageRequestDTO model)
        {
            var result = await _productsService.SetMainGalleryImage(model.ProductId, model.ImagePath);

            return Ok(result);
        }
    }
}
