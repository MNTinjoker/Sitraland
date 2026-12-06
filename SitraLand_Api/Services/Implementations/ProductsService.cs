using Microsoft.EntityFrameworkCore;
using SitraLand_Api.Configurations;
using SitraLand_Api.Data;
using SitraLand_Api.Models.CategoryModels;
using SitraLand_Api.Models.ProductGallery;
using SitraLand_Api.Models.ProductsModels;
using SitraLand_Api.Models.Response;
using SitraLand_Api.Services.Interfaces;
using System.Net;

namespace SitraLand_Api.Services.Implementations
{
    public class ProductsService : IProductsService
    {
        private const int MaxGalleryImagesPerRequest = 20;
        private static readonly string[] ValidImageTypes = { ".jpg", ".png", ".jpeg", ".webp", ".ico" };

        private readonly IImageService _imageService;
        private readonly DatabaseContext _databaseContext;

        public ProductsService(IImageService imageService, DatabaseContext databaseContext)
        {
            _imageService = imageService;
            _databaseContext = databaseContext;
        }

        public Task<ResponseGlobal> GetProduct(int productId) => GetProductInternal(productId, includeInactive: false);

        public Task<ResponseGlobal> GetProductForAdmin(int productId) => GetProductInternal(productId, includeInactive: true);

        private async Task<ResponseGlobal> GetProductInternal(int productId, bool includeInactive)
        {
            var result = new ResponseGlobal();

            var product = await _databaseContext.Products.AsNoTracking()
                .Where(x => x.ProductId == productId && (includeInactive || x.IsActive))
                .Select(p => new
                {
                    p.Count,
                    p.ProductDescription,
                    p.ExtraDetails,
                    p.ProductId,
                    p.ImageFolderPath,
                    p.IsActive,
                    p.ProductName,
                    p.Price,
                    p.CategoryId
                }).ToListAsync();

            var galleryImage = await _databaseContext.ProductGallerys.AsNoTracking()
                .Where(g => g.ProductId == productId)
                .Select(g => g.ImageFolderPath)
                .FirstOrDefaultAsync();

            var resolvedProduct = product
                .Select(p => new
                {
                    p.Count,
                    p.ProductDescription,
                    p.ExtraDetails,
                    p.ProductId,
                    ImageFolderPath = ProductImageResolver.Resolve(p.ImageFolderPath, galleryImage),
                    p.IsActive,
                    p.ProductName,
                    p.Price,
                    p.CategoryId
                }).ToList();

            result.Message = "success";
            result.Code = (int)HttpStatusCode.OK;
            result.Data = resolvedProduct;
            return result;
        }

        public async Task<ResponseGlobal> GetProducts(int page = 1, int pageSize = 10, string? search = null, string? sortField = null, string? sortOrder = null)
        {
            var result = new ResponseGlobal();

            page = page < 1 ? 1 : page;
            pageSize = pageSize is < 1 or > 200 ? 10 : pageSize;

            var query = _databaseContext.Products.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(p => p.ProductName.Contains(term) || p.ProductDescription.Contains(term));
            }

            query = (sortField?.ToLowerInvariant(), sortOrder?.ToLowerInvariant()) switch
            {
                ("productname", "desc") => query.OrderByDescending(p => p.ProductName),
                ("productname", _) => query.OrderBy(p => p.ProductName),
                ("count", "desc") => query.OrderByDescending(p => p.Count),
                ("count", _) => query.OrderBy(p => p.Count),
                ("price", "desc") => query.OrderByDescending(p => p.Price),
                ("price", _) => query.OrderBy(p => p.Price),
                ("isactive", "desc") => query.OrderByDescending(p => p.IsActive),
                ("isactive", _) => query.OrderBy(p => p.IsActive),
                _ => query.OrderByDescending(p => p.ProductId)
            };

            var totalCount = await query.CountAsync();

            var products = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => new
                {
                    p.Count,
                    p.ProductDescription,
                    p.ExtraDetails,
                    p.ProductId,
                    p.ImageFolderPath,
                    p.IsActive,
                    p.ProductName,
                    p.Price,
                    p.CategoryId
                }).ToListAsync();

            var galleries = await LoadGalleriesAsync(products.Select(p => p.ProductId).ToList());

            var resolvedProducts = products
                .Select(p => new
                {
                    p.Count,
                    p.ProductDescription,
                    p.ExtraDetails,
                    p.ProductId,
                    ImageFolderPath = ProductImageResolver.Resolve(p.ImageFolderPath, galleries.GetValueOrDefault(p.ProductId)),
                    p.IsActive,
                    p.ProductName,
                    p.Price,
                    p.CategoryId
                }).ToList();

            result.Message = "success";
            result.Code = (int)HttpStatusCode.OK;
            result.TotalCount = totalCount;
            result.Data = resolvedProducts;
            return result;
        }

        public async Task<ResponseGlobal> SaveProduct(SaveProductsDTO model)
        {
            var result = new ResponseGlobal();
            if (model == null)
            {
                result.Message = "Invalid Body Request";
                result.Code = (int)HttpStatusCode.BadRequest;
                return result;
            }

            Product? existingProduct = null;
            if (model.EditOrNewId != -1)
            {
                existingProduct = await _databaseContext.Products
                    .FirstOrDefaultAsync(q => q.ProductId == model.EditOrNewId);
                if (existingProduct == null)
                {
                    result.Message = "Submitted Data Is Invalid";
                    result.Code = (int)HttpStatusCode.NotFound;
                    return result;
                }
            }

            string imageFilePath = string.Empty;
            if (!string.IsNullOrEmpty(model.Image))
            {
                imageFilePath = SaveProductImage(model.Image, model.ImageName);
            }

            try
            {
                if (model.EditOrNewId == -1)
                {
                    model.ImageFolderPath = imageFilePath;
                    var product = model.ToProduct();
                    await _databaseContext.Products.AddAsync(product);
                    await _databaseContext.SaveChangesAsync();
                    result.Message = "Success";
                    result.Data = product.ProductId;
                    result.Code = (int)HttpStatusCode.OK;
                    return result;
                }

                if (!string.IsNullOrEmpty(imageFilePath))
                {
                    model.ImageFolderPath = imageFilePath;
                    model.MapTo(existingProduct!);
                    await _databaseContext.SaveChangesAsync();
                    result.Message = "Updated With Photo Change";
                    result.Data = 1;
                    result.Code = (int)HttpStatusCode.OK;
                    return result;
                }

                // Clearing the main-image reference does not delete the file: it may be
                // shared by a gallery, another product, or a historical order.
                var affected = await _databaseContext.Products
                    .Where(p => p.ProductId == model.EditOrNewId)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(x => x.ProductName, model.ProductName)
                        .SetProperty(x => x.ProductDescription, model.ProductDescription)
                        .SetProperty(x => x.CategoryId, model.CategoryId)
                        .SetProperty(x => x.Count, model.Count)
                        .SetProperty(x => x.ExtraDetails, model.ExtraDetails)
                        .SetProperty(x => x.IsActive, model.IsActive)
                        .SetProperty(x => x.Price, model.Price)
                        .SetProperty(x => x.ImageFolderPath, x => model.RemoveMainImage ? (string?)null : x.ImageFolderPath));

                if (affected == 0)
                {
                    result.Message = "Submitted Data Is Invalid";
                    result.Code = (int)HttpStatusCode.NotFound;
                    return result;
                }

                result.Message = model.RemoveMainImage ? "Updated and main image removed" : "Updated with out photo change";
                result.Data = 1;
                result.Code = (int)HttpStatusCode.OK;
                return result;
            }
            catch
            {
                await CleanupUnreferencedImageAsync(imageFilePath);
                throw;
            }
        }

        public async Task<ResponseGlobal> SetProductActive(int productId, bool isActive)
        {
            var result = new ResponseGlobal();
            if (productId < 1)
            {
                result.Message = "Invalid product id";
                result.Code = (int)HttpStatusCode.BadRequest;
                return result;
            }

            var affected = await _databaseContext.Products
                .Where(p => p.ProductId == productId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(p => p.IsActive, isActive));

            if (affected == 0)
            {
                result.Message = "Product not found";
                result.Code = (int)HttpStatusCode.NotFound;
                return result;
            }

            result.Message = isActive ? "Product activated" : "Product deactivated";
            result.Data = 1;
            result.Code = (int)HttpStatusCode.OK;
            return result;
        }

        public async Task<ResponseGlobal> DeleteProduct(int productId)
        {
            var result = new ResponseGlobal();
            if (productId < 1)
            {
                result.Message = "Invalid product id";
                result.Code = (int)HttpStatusCode.BadRequest;
                return result;
            }

            var product = await _databaseContext.Products
                .FirstOrDefaultAsync(p => p.ProductId == productId);
            if (product == null)
            {
                result.Message = "Product not found";
                result.Code = (int)HttpStatusCode.NotFound;
                return result;
            }

            var gallery = await _databaseContext.ProductGallerys
                .FirstOrDefaultAsync(g => g.ProductId == productId);
            var imagePaths = new List<string>();
            if (!string.IsNullOrWhiteSpace(product.ImageFolderPath))
            {
                imagePaths.Add(product.ImageFolderPath);
            }
            if (gallery?.ImageFolderPath != null)
            {
                imagePaths.AddRange(gallery.ImageFolderPath.Where(path => !string.IsNullOrWhiteSpace(path)));
            }

            // BasketItem stores a historical product-name, quantity and price snapshot.
            // There is intentionally no product FK, so old order details survive this hard delete.
            if (gallery != null)
            {
                _databaseContext.ProductGallerys.Remove(gallery);
            }
            _databaseContext.Products.Remove(product);
            await _databaseContext.SaveChangesAsync();

            var retainedImagePaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var remainingMainImages = await _databaseContext.Products.AsNoTracking()
                .Where(p => p.ImageFolderPath != null)
                .Select(p => p.ImageFolderPath!)
                .ToListAsync();
            var remainingGalleryImages = await _databaseContext.ProductGallerys.AsNoTracking()
                .Select(g => g.ImageFolderPath)
                .ToListAsync();
            retainedImagePaths.UnionWith(remainingMainImages);
            var historicalOrderImages = await _databaseContext.BasketItems.AsNoTracking()
                .Where(item => item.ImageFolderPath != null)
                .Select(item => item.ImageFolderPath!)
                .ToListAsync();
            var settingImages = await _databaseContext.SiteSettings.AsNoTracking()
                .Where(setting => setting.Value != null)
                .Select(setting => setting.Value!)
                .ToListAsync();
            retainedImagePaths.UnionWith(historicalOrderImages);
            retainedImagePaths.UnionWith(settingImages);
            foreach (var paths in remainingGalleryImages)
            {
                if (paths != null) retainedImagePaths.UnionWith(paths.Where(path => !string.IsNullOrWhiteSpace(path)));
            }

            foreach (var imagePath in imagePaths.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (!retainedImagePaths.Contains(imagePath))
                {
                    _imageService.TryDelete(imagePath);
                }
            }

            result.Message = "Product permanently deleted";
            result.Data = 1;
            result.Code = (int)HttpStatusCode.OK;
            return result;
        }

        public async Task<ResponseGlobal> GetCategories()
        {
            var result = new ResponseGlobal();

            var categories = await _databaseContext.Categories.AsNoTracking().ToListAsync();

            result.Message = "success";
            result.Code = (int)HttpStatusCode.OK;
            result.Data = categories;
            return result;
        }

        public async Task<ResponseGlobal> GetCategory(int categoryId, int page = 1, int pageSize = 16, string? search = null, string? sortField = null, string? sortOrder = null)
        {
            var result = new ResponseGlobal();

            page = page < 1 ? 1 : page;
            pageSize = pageSize is < 1 or > 100 ? 16 : pageSize;

            var query = _databaseContext.Products.AsNoTracking().Where(p => p.IsActive);
            if (categoryId != -1)
            {
                query = query.Where(p => p.CategoryId == categoryId);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(p => p.ProductName.Contains(term) || p.ProductDescription.Contains(term));
            }

            var totalCount = await query.CountAsync();

            // Sorting is deliberately whitelisted so client input can never become
            // a dynamic SQL expression. ProductId provides stable ordering for ties.
            query = (sortField?.ToLowerInvariant(), sortOrder?.ToLowerInvariant()) switch
            {
                ("productname", "desc") => query.OrderByDescending(p => p.ProductName).ThenByDescending(p => p.ProductId),
                ("productname", _) => query.OrderBy(p => p.ProductName).ThenByDescending(p => p.ProductId),
                ("price", "desc") => query.OrderBy(p => p.Price == null).ThenByDescending(p => p.Price).ThenByDescending(p => p.ProductId),
                ("price", _) => query.OrderBy(p => p.Price == null).ThenBy(p => p.Price).ThenByDescending(p => p.ProductId),
                ("count", "asc") => query.OrderBy(p => p.Count).ThenByDescending(p => p.ProductId),
                ("count", _) => query.OrderByDescending(p => p.Count).ThenByDescending(p => p.ProductId),
                _ => query.OrderByDescending(p => p.Count).ThenByDescending(p => p.ProductId)
            };

            // Only the fields the list needs, the description of the editor is heavy
            // and is loaded on the product page alone.
            var products = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => new
                {
                    p.Count,
                    p.ProductDescription,
                    p.ProductId,
                    p.ImageFolderPath,
                    p.IsActive,
                    p.ProductName,
                    p.Price,
                    p.CategoryId
                })
                .ToListAsync();

            var galleries = await LoadGalleriesAsync(products.Select(p => p.ProductId).ToList());

            var resolvedProducts = products
                .Select(p => new
                {
                    p.Count,
                    p.ProductDescription,
                    p.ProductId,
                    ImageFolderPath = ProductImageResolver.Resolve(p.ImageFolderPath, galleries.GetValueOrDefault(p.ProductId)),
                    p.IsActive,
                    p.ProductName,
                    p.Price,
                    p.CategoryId
                })
                .ToList();

            result.Message = "success";
            result.Code = (int)HttpStatusCode.OK;
            result.TotalCount = totalCount;
            result.Data = resolvedProducts;
            return result;
        }

        public async Task<ResponseGlobal> SaveCategory(SaveCategoryDTO model)
        {
            var result = new ResponseGlobal();

            if (model == null)
            {
                result.Message = "Invalid Body Request";
                result.Code = (int)HttpStatusCode.BadRequest;
                return result;
            }

            if (!string.IsNullOrEmpty(model.Image))
            {
                model.ImagePath = SaveProductImage(model.Image, model.ImageName);
            }

            if (model.EditOrNewId == -1)
            {
                var category = model.ToCategory();
                await _databaseContext.Categories.AddAsync(category);
                await _databaseContext.SaveChangesAsync();

                result.Message = "Success";
                result.Data = 1;
                result.Code = 200;
                return result;
            }

            var existing = await _databaseContext.Categories.FirstOrDefaultAsync(q => q.CategoryId == model.EditOrNewId);
            if (existing == null)
            {
                result.Message = "Submitted Data Is Invalid";
                result.Code = (int)HttpStatusCode.NotFound;
                return result;
            }

            existing.CategoryTitle = model.CategoryTitle;
            if (!string.IsNullOrEmpty(model.ImagePath))
            {
                existing.ImagePath = model.ImagePath;
            }
            else if (model.ImagePath == string.Empty)
            {
                existing.ImagePath = null;
            }

            await _databaseContext.SaveChangesAsync();

            result.Message = "Updated";
            result.Data = 1;
            result.Code = 200;
            return result;
        }

        public async Task<ResponseGlobal> DeleteCategory(int categoryId)
        {
            var result = new ResponseGlobal();

            if (categoryId < 1)
            {
                result.Message = "Invalid Body Request";
                return result;
            }

            var categoryExists = await _databaseContext.Categories.AnyAsync(q => q.CategoryId == categoryId);
            if (!categoryExists)
            {
                result.Message = "Submitted Data Is Invalid";
                return result;
            }

            var hasProducts = await _databaseContext.Products.AnyAsync(p => p.CategoryId == categoryId);
            if (hasProducts)
            {
                result.Message = "This category still has products and cannot be deleted";
                result.Code = (int)HttpStatusCode.Conflict;
                return result;
            }

            await _databaseContext.Categories.Where(c => c.CategoryId == categoryId).ExecuteDeleteAsync();

            result.Message = "Success";
            result.Code = (int)HttpStatusCode.OK;
            return result;
        }

        public async Task<ResponseGlobal> SaveProductGallery(SaveProductGalleryDTO model)
        {
            var result = new ResponseGlobal();
            if (model == null || model.ProductId < 1)
            {
                result.Message = "Invalid Body Request";
                result.Code = (int)HttpStatusCode.BadRequest;
                return result;
            }
            if (model.ImageList == null || model.ImageList.Count == 0)
            {
                result.Message = "No image was submitted";
                result.Code = (int)HttpStatusCode.BadRequest;
                return result;
            }
            if (model.ImageList.Count > MaxGalleryImagesPerRequest)
            {
                result.Message = $"At most {MaxGalleryImagesPerRequest} images can be uploaded at once";
                result.Code = (int)HttpStatusCode.BadRequest;
                return result;
            }

            var productExists = await _databaseContext.Products.AnyAsync(p => p.ProductId == model.ProductId);
            if (!productExists)
            {
                result.Message = "Submitted Data Is Invalid";
                result.Code = (int)HttpStatusCode.NotFound;
                return result;
            }

            foreach (var image in model.ImageList)
            {
                var extension = Path.GetExtension(image.ImageName)?.ToLowerInvariant();
                if (string.IsNullOrWhiteSpace(image.Image) ||
                    string.IsNullOrWhiteSpace(image.ImageName) ||
                    string.IsNullOrEmpty(extension) ||
                    Array.IndexOf(ValidImageTypes, extension) == -1)
                {
                    result.Message = "Invalid product file";
                    result.Code = (int)HttpStatusCode.BadRequest;
                    return result;
                }
            }

            var imagePaths = new List<string>();
            try
            {
                foreach (var image in model.ImageList)
                {
                    imagePaths.Add(SaveProductImage(image.Image, image.ImageName));
                }

                var gallery = await _databaseContext.ProductGallerys
                    .FirstOrDefaultAsync(g => g.ProductId == model.ProductId);
                if (gallery == null)
                {
                    gallery = new ProductGallery
                    {
                        ProductId = model.ProductId,
                        ImageFolderPath = imagePaths
                    };
                    await _databaseContext.ProductGallerys.AddAsync(gallery);
                }
                else
                {
                    gallery.ImageFolderPath ??= new List<string>();
                    gallery.ImageFolderPath.AddRange(imagePaths);
                }

                await _databaseContext.SaveChangesAsync();
                result.Message = "Success";
                result.Data = 1;
                result.Code = (int)HttpStatusCode.OK;
                return result;
            }
            catch
            {
                foreach (var imagePath in imagePaths)
                {
                    await CleanupUnreferencedImageAsync(imagePath);
                }
                throw;
            }
        }

        public async Task<ResponseGlobal> GetProductGallery(int productId)
        {
            var result = new ResponseGlobal();

            if (productId < 1)
            {
                result.Message = "Invalid Body Request";
                result.Code = (int)HttpStatusCode.BadRequest;
                return result;
            }

            var images = await _databaseContext.ProductGallerys.AsNoTracking()
                .Where(g => g.ProductId == productId)
                .Select(g => g.ImageFolderPath)
                .FirstOrDefaultAsync();

            result.Message = "success";
            result.Code = (int)HttpStatusCode.OK;
            result.Data = images ?? new List<string>();
            return result;
        }

        public async Task<ResponseGlobal> DeleteProductGalleryImage(int productId, string? imagePath)
        {
            var result = new ResponseGlobal();

            if (productId < 1 || string.IsNullOrWhiteSpace(imagePath))
            {
                result.Message = "Invalid Body Request";
                result.Code = (int)HttpStatusCode.BadRequest;
                return result;
            }

            var gallery = await _databaseContext.ProductGallerys
                .FirstOrDefaultAsync(g => g.ProductId == productId);

            if (gallery?.ImageFolderPath == null || !gallery.ImageFolderPath.Contains(imagePath))
            {
                result.Message = "Submitted Data Is Invalid";
                result.Code = (int)HttpStatusCode.NotFound;
                return result;
            }

            gallery.ImageFolderPath.Remove(imagePath);

            var product = await _databaseContext.Products.FirstOrDefaultAsync(p => p.ProductId == productId);
            if (product != null && string.Equals(product.ImageFolderPath, imagePath, StringComparison.OrdinalIgnoreCase))
            {
                // If the removed image was the main photo, fall back to the next gallery photo.
                product.ImageFolderPath = gallery.ImageFolderPath.FirstOrDefault();
            }

            await _databaseContext.SaveChangesAsync();

            // A gallery image can also be referenced by another product's main photo
            // or gallery. Retain the physical file until no product references it.
            var referencedByMainImage = await _databaseContext.Products.AsNoTracking()
                .AnyAsync(p => p.ImageFolderPath == imagePath);
            var galleryPaths = await _databaseContext.ProductGallerys.AsNoTracking()
                .Select(g => g.ImageFolderPath)
                .ToListAsync();
            var referencedByGallery = galleryPaths.Any(paths =>
                paths?.Contains(imagePath, StringComparer.OrdinalIgnoreCase) == true);
            var referencedByOrder = await _databaseContext.BasketItems.AsNoTracking()
                .AnyAsync(item => item.ImageFolderPath == imagePath);
            var referencedBySetting = await _databaseContext.SiteSettings.AsNoTracking()
                .AnyAsync(setting => setting.Value == imagePath);

            if (!referencedByMainImage && !referencedByGallery && !referencedByOrder && !referencedBySetting)
            {
                _imageService.TryDelete(imagePath);
            }

            result.Message = "Success";
            result.Code = (int)HttpStatusCode.OK;
            result.Data = 1;
            return result;
        }

        public async Task<ResponseGlobal> SetMainGalleryImage(int productId, string? imagePath)
        {
            var result = new ResponseGlobal();

            if (productId < 1 || string.IsNullOrWhiteSpace(imagePath))
            {
                result.Message = "Invalid Body Request";
                result.Code = (int)HttpStatusCode.BadRequest;
                return result;
            }

            var product = await _databaseContext.Products.FirstOrDefaultAsync(p => p.ProductId == productId);
            if (product == null)
            {
                result.Message = "Submitted Data Is Invalid";
                result.Code = (int)HttpStatusCode.NotFound;
                return result;
            }

            var gallery = await _databaseContext.ProductGallerys.AsNoTracking()
                .FirstOrDefaultAsync(g => g.ProductId == productId);

            if (gallery?.ImageFolderPath == null || !gallery.ImageFolderPath.Contains(imagePath))
            {
                result.Message = "Submitted Data Is Invalid";
                result.Code = (int)HttpStatusCode.NotFound;
                return result;
            }

            // The selected gallery photo becomes the main photo shown for the product.
            product.ImageFolderPath = imagePath;
            await _databaseContext.SaveChangesAsync();

            result.Message = "Success";
            result.Code = (int)HttpStatusCode.OK;
            result.Data = 1;
            return result;
        }

        private async Task CleanupUnreferencedImageAsync(string? imagePath)
        {
            if (string.IsNullOrWhiteSpace(imagePath))
            {
                return;
            }

            try
            {
                var referencedByProduct = await _databaseContext.Products.AsNoTracking()
                    .AnyAsync(p => p.ImageFolderPath == imagePath);
                var galleries = await _databaseContext.ProductGallerys.AsNoTracking()
                    .Select(g => g.ImageFolderPath)
                    .ToListAsync();
                var referencedByGallery = galleries.Any(paths =>
                    paths?.Contains(imagePath, StringComparer.OrdinalIgnoreCase) == true);
                var referencedByOrder = await _databaseContext.BasketItems.AsNoTracking()
                    .AnyAsync(item => item.ImageFolderPath == imagePath);
                var referencedBySetting = await _databaseContext.SiteSettings.AsNoTracking()
                    .AnyAsync(setting => setting.Value == imagePath);

                if (!referencedByProduct && !referencedByGallery && !referencedByOrder && !referencedBySetting)
                {
                    _imageService.TryDelete(imagePath);
                }
            }
            catch
            {
                // Fail closed: retain the file if the database cannot confirm it is unreferenced.
            }
        }

        private string SaveProductImage(string base64Content, string? fileName)
        {
            var type = Path.GetExtension(fileName)?.ToLowerInvariant();
            if (string.IsNullOrEmpty(type) || Array.IndexOf(ValidImageTypes, type) == -1)
            {
                throw new InvalidOperationException("Invalid product file");
            }

            return _imageService.SaveBase64(base64Content, "Products", type, 2);
        }

        // The gallery of the products on the current page, keyed by product id,
        // so the photo resolution does not query the gallery for every row.
        private async Task<Dictionary<int, List<string>?>> LoadGalleriesAsync(List<int> productIds)
        {
            var galleries = new Dictionary<int, List<string>?>();

            if (productIds.Count == 0)
            {
                return galleries;
            }

            var rows = await _databaseContext.ProductGallerys.AsNoTracking()
                .Where(g => productIds.Contains(g.ProductId))
                .Select(g => new { g.ProductId, g.ImageFolderPath })
                .ToListAsync();

            foreach (var row in rows)
            {
                galleries[row.ProductId] = row.ImageFolderPath;
            }

            return galleries;
        }
    }
}
