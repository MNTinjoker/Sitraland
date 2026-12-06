namespace SitraLand_Api.Data
{
    public class Basket
    {
        public int BasketId { get; set; }
        public string? UserId { get; set; }
        public string Name { get; set; }
        public string LastName { get; set; }
        public string Address { get; set; }
        public string NationalCode { get; set; }
        public Guid? RequestId { get; set; }
        public int[] Count { get; set; }
        public int[] ProductId { get; set; }
        public string Mobile { get; set; }
        public int Status { get; set; }
        public string? BasketCode { get; set; }
        public string Ostan { get; set; }
        public string? Tozihat { get; set; }
        public string Titles { get; set; }
        public int[] LastCount { get; set; }
        public string BasketDate { get; set; }
        public long TotalPrice { get; set; }
        public ICollection<BasketItem> Items { get; set; } = new List<BasketItem>();
    }
}
