using Microsoft.EntityFrameworkCore;
using SitraLand_Api.Data;
using SitraLand_Api.Models.BasketModels;
using SitraLand_Api.Models.Response;
using SitraLand_Api.Services.Interfaces;
using System.Net;
using System.Data;
using System.Security.Cryptography;

namespace SitraLand_Api.Services.Implementations
{
    public class BasketService : IBasketService
    {
        private const int MaxBasketItems = 100;
        private const int MaxBasketProductsLookup = 100;

        private readonly DatabaseContext _dbContext;

        public BasketService(DatabaseContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<ResponseGlobal> SaveBasket(SaveBasketDTO model, string? userId = null)
        {
            var result = new ResponseGlobal();

            if (model.ProductId == null || model.ProductId.Length == 0 ||
                model.Count == null || model.Count.Length != model.ProductId.Length)
            {
                return InvalidBasketResult("Invalid products list");
            }

            if (model.ProductId.Length > MaxBasketItems)
            {
                return InvalidBasketResult($"A basket cannot contain more than {MaxBasketItems} items");
            }

            if (model.ProductId.Any(id => id < 1) || model.Count.Any(count => count < 1))
            {
                return InvalidBasketResult("Invalid product or quantity");
            }

            if (model.ProductId.Distinct().Count() != model.ProductId.Length)
            {
                return InvalidBasketResult("Duplicate products are not allowed");
            }

            if (!model.RequestId.HasValue || model.RequestId.Value == Guid.Empty)
            {
                return InvalidBasketResult("A valid request ID is required");
            }

            // Serializable isolation plus the filtered unique index serializes concurrent
            // retries using the same request ID before any inventory can be reserved.
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var existingBasket = await _dbContext.Baskets.AsNoTracking()
                .FirstOrDefaultAsync(b => b.RequestId == model.RequestId.Value);
            if (existingBasket != null)
            {
                return ExistingRequestResult(existingBasket, model, userId);
            }

            var productIds = model.ProductId;
            var products = await _dbContext.Products.AsNoTracking()
                .Where(p => productIds.Contains(p.ProductId))
                .Select(p => new
                {
                    p.ProductId,
                    p.ProductName,
                    p.Price,
                    p.Count,
                    p.IsActive,
                    p.ImageFolderPath
                })
                .ToListAsync();

            if (products.Count != productIds.Length)
            {
                return InvalidBasketResult("One or more products no longer exist");
            }

            if (products.Any(product => !product.IsActive))
            {
                result.Message = "One or more products are no longer available";
                result.Code = (int)HttpStatusCode.Conflict;
                return result;
            }

            var hasUnpricedProducts = products.Any(product => !product.Price.HasValue);

            var productsById = products.ToDictionary(p => p.ProductId);

            long totalPrice = 0;
            var titles = new List<string>(productIds.Length);
            var remainingCounts = new int[productIds.Length];

            for (var i = 0; i < productIds.Length; i++)
            {
                var product = productsById[productIds[i]];
                var quantity = model.Count[i];

                if (product.Count < quantity)
                {
                    result.Message = $"Not enough stock for '{product.ProductName}'";
                    result.Code = (int)HttpStatusCode.Conflict;
                    return result;
                }

                try
                {
                    if (product.Price.HasValue)
                    {
                        totalPrice = checked(totalPrice + checked((long)product.Price.Value * quantity));
                    }
                }
                catch (OverflowException)
                {
                    // Reject the order before reserving any inventory if its total cannot
                    // be represented by the Basket.TotalPrice database column.
                    return InvalidBasketResult("Basket total exceeds the supported amount");
                }
                titles.Add(product.ProductName);
                remainingCounts[i] = product.Count - quantity;
            }

            // A mixed basket has no final payable total until every unpriced item is quoted.
            if (hasUnpricedProducts)
            {
                totalPrice = 0;
            }

            // Decrement stock atomically: the guard in the WHERE clause prevents overselling
            // when two orders compete for the same product.
            for (var i = 0; i < productIds.Length; i++)
            {
                var quantity = model.Count[i];
                var affected = await _dbContext.Products
                    .Where(p => p.ProductId == productIds[i] && p.IsActive && p.Count >= quantity)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(x => x.Count, x => x.Count - quantity));

                if (affected != 1)
                {
                    await transaction.RollbackAsync();

                    result.Message = $"Not enough stock for '{productsById[productIds[i]].ProductName}'";
                    result.Code = (int)HttpStatusCode.Conflict;
                    return result;
                }
            }

            var basketCode = await GenerateUniqueBasketCodeAsync();

            var basket = new Basket
            {
                UserId = userId,
                Name = model.Name,
                LastName = model.LastName,
                Address = model.Address,
                NationalCode = model.NationalCode ?? string.Empty,
                RequestId = model.RequestId,
                Count = model.Count,
                ProductId = model.ProductId,
                Mobile = model.Mobile,
                Status = 0,
                BasketCode = basketCode,
                Ostan = model.Ostan,
                Tozihat = model.Tozihat,
                Titles = string.Join(',', titles),
                LastCount = remainingCounts,
                BasketDate = string.IsNullOrWhiteSpace(model.BasketDate)
                    ? DateTime.Now.ToString("yyyy/MM/dd")
                    : model.BasketDate,
                TotalPrice = totalPrice,
                Items = products.Select(product => new BasketItem
                {
                    ProductId = product.ProductId,
                    ProductName = product.ProductName,
                    Quantity = model.Count[Array.IndexOf(productIds, product.ProductId)],
                    UnitPrice = product.Price,
                    ImageFolderPath = product.ImageFolderPath
                }).ToList()
            };

            await _dbContext.Baskets.AddAsync(basket);
            await _dbContext.SaveChangesAsync();

            await transaction.CommitAsync();

            result.Message = basketCode;
            result.Code = (int)HttpStatusCode.OK;
            result.Data = totalPrice;
            return result;
        }

        public async Task<ResponseGlobal> GetAllBasket(int page = 1, int pageSize = 10, int? status = null, string? search = null)
        {
            var result = new ResponseGlobal();

            page = page < 1 ? 1 : page;
            pageSize = pageSize is < 1 or > 200 ? 10 : pageSize;

            IQueryable<Basket> query = _dbContext.Baskets.AsNoTracking().Include(b => b.Items);

            if (status.HasValue)
            {
                query = query.Where(b => b.Status == status.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(b =>
                    b.BasketCode != null && b.BasketCode.Contains(term) ||
                    b.Name.Contains(term) ||
                    b.LastName.Contains(term) ||
                    b.Mobile.Contains(term) ||
                    b.Ostan.Contains(term));
            }

            var totalCount = await query.CountAsync();

            var baskets = await query
                .OrderByDescending(b => b.BasketId)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            result.Message = "success";
            result.Code = (int)HttpStatusCode.OK;
            result.TotalCount = totalCount;
            result.Data = baskets;
            return result;
        }

        public async Task<ResponseGlobal> GetCustomerOrders(string userId, int page = 1, int pageSize = 10, int? status = null)
        {
            page = page < 1 ? 1 : page;
            pageSize = pageSize is < 1 or > 100 ? 10 : pageSize;

            IQueryable<Basket> query = _dbContext.Baskets.AsNoTracking()
                .Where(b => b.UserId == userId)
                .Include(b => b.Items);

            if (status.HasValue)
                query = query.Where(b => b.Status == status.Value);

            var totalCount = await query.CountAsync();
            var baskets = await query.OrderByDescending(b => b.BasketId)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new ResponseGlobal
            {
                Message = "success",
                Code = (int)HttpStatusCode.OK,
                TotalCount = totalCount,
                Data = baskets
            };
        }

        public async Task<ResponseGlobal> GetCustomerBasket(string basketCode, string userId)
        {
            if (string.IsNullOrWhiteSpace(basketCode) || string.IsNullOrWhiteSpace(userId))
                return new ResponseGlobal { Message = "Invalid request", Code = (int)HttpStatusCode.BadRequest };

            // Ownership is part of the database predicate; never fetch by public order code alone.
            var basket = await _dbContext.Baskets.AsNoTracking()
                .Include(b => b.Items)
                .FirstOrDefaultAsync(b => b.BasketCode == basketCode && b.UserId == userId);

            if (basket == null)
                return new ResponseGlobal { Message = "Order not found", Code = (int)HttpStatusCode.NotFound };

            return new ResponseGlobal { Message = "success", Code = (int)HttpStatusCode.OK, Data = basket };
        }

        public async Task<List<object>> GetBasketProducts(int[] products)
        {
            if (products == null || products.Length == 0 || products.Length > MaxBasketProductsLookup)
            {
                return new List<object>();
            }

            var ids = products.Where(id => id > 0).Distinct().ToArray();
            if (ids.Length == 0)
            {
                return new List<object>();
            }

            // Single query for all requested products instead of one query per product.
            var rows = await _dbContext.Products.AsNoTracking()
                .Where(x => ids.Contains(x.ProductId) && x.IsActive)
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
                })
                .ToListAsync();

            var rowsById = rows.ToDictionary(r => r.ProductId);

            // The client relies on an array of single-item arrays, in the same order as the request.
            var result = new List<object>(products.Length);
            foreach (var id in products)
            {
                var item = new List<object>();
                if (rowsById.TryGetValue(id, out var row))
                {
                    item.Add(row);
                }

                result.Add(item);
            }

            return result;
        }

        public async Task<ResponseGlobal> GetBasket(string basketCode)
        {
            var result = new ResponseGlobal();

            if (string.IsNullOrWhiteSpace(basketCode))
            {
                result.Message = "Invalid Body Request";
                result.Code = (int)HttpStatusCode.BadRequest;
                return result;
            }

            var basket = await _dbContext.Baskets.AsNoTracking()
                .Include(b => b.Items)
                .FirstOrDefaultAsync(q => q.BasketCode == basketCode);

            if (basket == null)
            {
                result.Message = "Submitted Data Is Invalid";
                result.Code = (int)HttpStatusCode.NotFound;
                return result;
            }

            result.Message = "success";
            result.Code = (int)HttpStatusCode.OK;
            result.Data = basket;
            return result;
        }

        public async Task<ResponseGlobal> UpdateBasket(int basketId, UpdateBasketDTO model)
        {
            var result = new ResponseGlobal();

            if (basketId < 1)
            {
                result.Message = "Invalid Body Request";
                result.Code = (int)HttpStatusCode.BadRequest;
                return result;
            }

            if (model.Status == 2)
            {
                return await CancelBasket(basketId);
            }

            if (model.Status != 1)
            {
                return InvalidBasketResult("Unsupported order status transition");
            }

            var affected = await _dbContext.Baskets
                .Where(b => b.BasketId == basketId && b.Status == 0)
                .ExecuteUpdateAsync(setters => setters.SetProperty(b => b.Status, 1));

            if (affected == 0)
            {
                result.Message = "Order not found or cannot be shipped from its current status";
                result.Code = (int)HttpStatusCode.Conflict;
                return result;
            }

            result.Message = "Success";
            result.Code = (int)HttpStatusCode.OK;
            return result;
        }

        public async Task<ResponseGlobal> DeleteBasket(int basketId)
        {
            // Keep the order record as an audit/idempotency tombstone. Deleting it would
            // allow a retry with the same RequestId to create a second order and reserve stock again.
            // Pending orders are cancelled through the same atomic transition as the cancel endpoint;
            // shipped or already-cancelled orders remain immutable.
            return await CancelBasket(basketId);
        }

        public async Task<ResponseGlobal> SendOrderConfirm(string basketCode)
        {
            var result = new ResponseGlobal();

            var affected = await _dbContext.Baskets
                .Where(b => b.BasketCode == basketCode && b.Status == 0)
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.Status, 1));

            if (affected == 0)
            {
                result.Message = "Submitted Data Is Invalid";
                result.Code = (int)HttpStatusCode.NotFound;
                return result;
            }

            result.Message = "Confirmed Send This Order";
            result.Code = (int)HttpStatusCode.OK;
            return result;
        }

        public async Task<ResponseGlobal> CancelBasket(int basketId)
        {
            var result = new ResponseGlobal();
            if (basketId < 1) return InvalidBasketResult("Invalid Body Request");

            await using var transaction = await _dbContext.Database.BeginTransactionAsync();

            // Claim the pending -> cancelled transition atomically. Concurrent cancellation
            // requests can only win once, so inventory is never restored twice.
            var claimed = await _dbContext.Baskets
                .Where(b => b.BasketId == basketId && b.Status == 0)
                .ExecuteUpdateAsync(setters => setters.SetProperty(b => b.Status, 2));

            if (claimed == 0)
            {
                var exists = await _dbContext.Baskets.AnyAsync(b => b.BasketId == basketId);
                result.Message = exists ? "Only pending orders can be cancelled" : "Submitted Data Is Invalid";
                result.Code = exists ? (int)HttpStatusCode.Conflict : (int)HttpStatusCode.NotFound;
                return result;
            }

            var basket = await _dbContext.Baskets.Include(b => b.Items)
                .FirstAsync(b => b.BasketId == basketId);

            await RestoreStockAsync(basket);
            await transaction.CommitAsync();

            result.Message = "Order cancelled and stock restored";
            result.Code = (int)HttpStatusCode.OK;
            return result;
        }

        private async Task RestoreStockAsync(Basket basket)
        {
            if (basket.Items.Count > 0)
            {
                foreach (var item in basket.Items)
                {
                    await _dbContext.Products.Where(p => p.ProductId == item.ProductId)
                        .ExecuteUpdateAsync(setters => setters.SetProperty(p => p.Count, p => p.Count + item.Quantity));
                }
                return;
            }

            // Compatibility fallback for pre-migration orders.
            for (var index = 0; index < basket.ProductId.Length && index < basket.Count.Length; index++)
            {
                var productId = basket.ProductId[index];
                var quantity = basket.Count[index];
                await _dbContext.Products.Where(p => p.ProductId == productId)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(p => p.Count, p => p.Count + quantity));
            }
        }

        private static ResponseGlobal ExistingRequestResult(Basket existingBasket, SaveBasketDTO model, string? userId)
        {
            var sameRequest =
                existingBasket.UserId == userId &&
                existingBasket.Name == model.Name &&
                existingBasket.LastName == model.LastName &&
                existingBasket.Address == model.Address &&
                existingBasket.NationalCode == (model.NationalCode ?? string.Empty) &&
                existingBasket.Mobile == model.Mobile &&
                existingBasket.Ostan == model.Ostan &&
                existingBasket.Tozihat == model.Tozihat &&
                existingBasket.ProductId.SequenceEqual(model.ProductId) &&
                existingBasket.Count.SequenceEqual(model.Count);

            if (!sameRequest)
            {
                return new ResponseGlobal
                {
                    Message = "This request ID has already been used for a different order",
                    Code = (int)HttpStatusCode.Conflict
                };
            }

            return new ResponseGlobal
            {
                Message = existingBasket.BasketCode ?? string.Empty,
                Code = (int)HttpStatusCode.OK,
                Data = existingBasket.TotalPrice
            };
        }

        private static ResponseGlobal InvalidBasketResult(string message)
        {
            return new ResponseGlobal
            {
                Message = message,
                Code = (int)HttpStatusCode.BadRequest
            };
        }

        private async Task<string> GenerateUniqueBasketCodeAsync()
        {
            for (var attempt = 0; attempt < 20; attempt++)
            {
                var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
                if (!await _dbContext.Baskets.AnyAsync(b => b.BasketCode == code))
                {
                    return code;
                }
            }

            throw new InvalidOperationException("Could not generate a unique basket code.");
        }
    }
}
