using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SitraLand_Api.Data;
namespace SitraLand_Api.Controllers;
[ApiController]
[Route("api/customCollections")]
public class CustomCollectionsController : ControllerBase
{
 private readonly DatabaseContext _db;
 public CustomCollectionsController(DatabaseContext db) => _db = db;

 [HttpGet("public"), AllowAnonymous]
 public async Task<IActionResult> GetPublic()
 {
  var collections = await _db.CustomProductCollections.AsNoTracking().Where(x => x.IsActive)
   .OrderBy(x => x.SortOrder).ThenBy(x => x.CollectionId)
   .Select(x => new { id = x.CollectionId, title = x.Title, subtitle = x.Subtitle, displayMode = x.DisplayMode })
   .ToListAsync();
  var collectionIds = collections.Select(x => x.id).ToList();
  var products = await _db.CustomProductCollectionItems.AsNoTracking()
   .Where(i => collectionIds.Contains(i.CollectionId) && i.Product.IsActive)
   .OrderBy(i => i.CollectionId).ThenBy(i => i.SortOrder).ThenBy(i => i.ProductId)
   .Select(i => new { collectionId = i.CollectionId, productId = i.Product.ProductId,
    productName = i.Product.ProductName, price = i.Product.Price, count = i.Product.Count,
    imageFolderPath = i.Product.ImageFolderPath }).ToListAsync();
  var rows = collections.Select(c => new { c.id, c.title, c.subtitle, c.displayMode,
   products = products.Where(p => p.collectionId == c.id)
    .Select(p => new { p.productId, p.productName, p.price, p.count, p.imageFolderPath }).ToList()
  }).Where(c => c.products.Count > 0).ToList();
  return Ok(new { code = 200, message = "success", data = rows });
 }

 [HttpGet("admin"), Authorize(Roles = "Admin")]
 public async Task<IActionResult> GetAdmin()
 {
  var rows = await _db.CustomProductCollections.AsNoTracking().OrderBy(x => x.SortOrder).ThenBy(x => x.CollectionId)
   .Select(x => new { id = x.CollectionId, title = x.Title, subtitle = x.Subtitle, isActive = x.IsActive,
    sortOrder = x.SortOrder, displayMode = x.DisplayMode, productIds = x.Items.OrderBy(i => i.SortOrder).Select(i => i.ProductId).ToList() }).ToListAsync();
  return Ok(new { code = 200, data = rows });
 }

 [HttpPost("save"), Authorize(Roles = "Admin")]
 public async Task<IActionResult> Save([FromBody] SaveCollectionRequest request)
 {
  if (request == null || string.IsNullOrWhiteSpace(request.Title) || request.Title.Trim().Length > 120)
   return BadRequest(new { message = "عنوان مجموعه الزامی و حداکثر ۱۲۰ کاراکتر است." });
  if (request.Subtitle?.Length > 300) return BadRequest(new { message = "توضیحات حداکثر ۳۰۰ کاراکتر است." });
  CustomProductCollection entity;
  if (request.Id > 0) {
   entity = await _db.CustomProductCollections.FirstOrDefaultAsync(x => x.CollectionId == request.Id);
   if (entity == null) return NotFound(new { message = "مجموعه پیدا نشد." });
  } else { entity = new CustomProductCollection(); _db.CustomProductCollections.Add(entity); }
  entity.Title = request.Title.Trim();
  entity.Subtitle = string.IsNullOrWhiteSpace(request.Subtitle) ? null : request.Subtitle.Trim();
  entity.IsActive = request.IsActive;
  entity.SortOrder = Math.Clamp(request.SortOrder, 0, 100000);
  entity.DisplayMode = request.DisplayMode == "grid" ? "grid" : "carousel";
  await _db.SaveChangesAsync();
  return Ok(new { code = 200, data = entity.CollectionId, message = "success" });
 }

 [HttpPost("delete/{id:int}"), Authorize(Roles = "Admin")]
 public async Task<IActionResult> Delete(int id)
 {
  var entity = await _db.CustomProductCollections.FirstOrDefaultAsync(x => x.CollectionId == id);
  if (entity == null) return NotFound(new { message = "مجموعه پیدا نشد." });
  _db.CustomProductCollections.Remove(entity);
  await _db.SaveChangesAsync();
  return Ok(new { code = 200, data = 1, message = "success" });
 }

 [HttpPost("{collectionId:int}/products"), Authorize(Roles = "Admin")]
 public async Task<IActionResult> SetCollectionProducts(int collectionId, [FromBody] SetCollectionProductsRequest request)
 {
  if (!await _db.CustomProductCollections.AnyAsync(x => x.CollectionId == collectionId)) return NotFound(new { message = "مجموعه پیدا نشد." });
  var ids = (request?.ProductIds ?? new List<int>()).Where(x => x > 0).Distinct().ToList();
  var valid = await _db.Products.Where(x => ids.Contains(x.ProductId)).Select(x => x.ProductId).ToListAsync();
  if (valid.Count != ids.Count) return BadRequest(new { message = "یکی از محصولات انتخاب‌شده معتبر نیست." });
  await using var tx = await _db.Database.BeginTransactionAsync();
  _db.CustomProductCollectionItems.RemoveRange(_db.CustomProductCollectionItems.Where(x => x.CollectionId == collectionId));
  for (var i = 0; i < ids.Count; i++) _db.CustomProductCollectionItems.Add(new CustomProductCollectionItem { CollectionId = collectionId, ProductId = ids[i], SortOrder = i });
  await _db.SaveChangesAsync();
  await tx.CommitAsync();
  return Ok(new { code = 200, data = 1, message = "success" });
 }

 [HttpGet("product/{productId:int}"), Authorize(Roles = "Admin")]
 public async Task<IActionResult> GetProductCollections(int productId)
 {
  if (!await _db.Products.AnyAsync(x => x.ProductId == productId)) return NotFound(new { message = "محصول پیدا نشد." });
  var ids = await _db.CustomProductCollectionItems.AsNoTracking().Where(x => x.ProductId == productId).Select(x => x.CollectionId).ToListAsync();
  return Ok(new { code = 200, data = ids });
 }

 [HttpPost("product/{productId:int}"), Authorize(Roles = "Admin")]
 public async Task<IActionResult> SetProductCollections(int productId, [FromBody] SetProductCollectionsRequest request)
 {
  if (!await _db.Products.AnyAsync(x => x.ProductId == productId)) return NotFound(new { message = "محصول پیدا نشد." });
  var ids = (request?.CollectionIds ?? new List<int>()).Where(x => x > 0).Distinct().ToList();
  var valid = await _db.CustomProductCollections.Where(x => ids.Contains(x.CollectionId)).Select(x => x.CollectionId).ToListAsync();
  if (valid.Count != ids.Count) return BadRequest(new { message = "یکی از مجموعه‌های انتخاب‌شده معتبر نیست." });
  await using var tx = await _db.Database.BeginTransactionAsync();
  _db.CustomProductCollectionItems.RemoveRange(_db.CustomProductCollectionItems.Where(x => x.ProductId == productId));
  foreach (var id in ids) _db.CustomProductCollectionItems.Add(new CustomProductCollectionItem { ProductId = productId, CollectionId = id });
  await _db.SaveChangesAsync();
  await tx.CommitAsync();
  return Ok(new { code = 200, data = 1, message = "success" });
 }

 public sealed class SaveCollectionRequest { public int Id { get; set; } public string Title { get; set; } = string.Empty; public string? Subtitle { get; set; } public bool IsActive { get; set; } = true; public int SortOrder { get; set; } public string? DisplayMode { get; set; } }
 public sealed class SetCollectionProductsRequest { public List<int> ProductIds { get; set; } = new(); }
 public sealed class SetProductCollectionsRequest { public List<int> CollectionIds { get; set; } = new(); }
}