namespace SitraLand_Api.Data
{
    public class BasketItem
    {
        public int BasketItemId { get; set; }
        public int BasketId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public int? UnitPrice { get; set; }
        public string? ImageFolderPath { get; set; }
    }
}