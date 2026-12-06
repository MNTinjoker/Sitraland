using SitraLand_Api.Models.BasketModels;
using SitraLand_Api.Models.Response;

namespace SitraLand_Api.Services.Interfaces
{
    public interface IBasketService
    {
        Task<ResponseGlobal> SaveBasket(SaveBasketDTO model, string? userId = null);
        Task<ResponseGlobal> GetCustomerOrders(string userId, int page = 1, int pageSize = 10, int? status = null);
        Task<ResponseGlobal> GetCustomerBasket(string basketCode, string userId);
        Task<ResponseGlobal> GetAllBasket(int page = 1, int pageSize = 10, int? status = null, string? search = null);
        Task<ResponseGlobal> GetBasket(string basketCode);
        Task<List<object>> GetBasketProducts(int[] products);
        Task<ResponseGlobal> UpdateBasket(int basketId, UpdateBasketDTO model);
        Task<ResponseGlobal> DeleteBasket(int basketId);
        Task<ResponseGlobal> CancelBasket(int basketId);
        Task<ResponseGlobal> SendOrderConfirm(string basketCode);
    }
}
