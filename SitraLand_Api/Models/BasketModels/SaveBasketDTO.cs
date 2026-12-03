using System.ComponentModel.DataAnnotations;

namespace SitraLand_Api.Models.BasketModels
{
    public class SaveBasketDTO
    {
        [Required]
        [StringLength(100, MinimumLength = 1)]
        public string Name { get; set; }

        [Required]
        [StringLength(100, MinimumLength = 1)]
        public string LastName { get; set; }

        [Required]
        [StringLength(1000, MinimumLength = 5)]
        public string Address { get; set; }

        [Range(1, 9999999999)]
        public long NationalCode { get; set; }

        [Required]
        [MinLength(1)]
        [MaxLength(100)]
        public int[] Count { get; set; }

        [Required]
        [MinLength(1)]
        [MaxLength(100)]
        public int[] ProductId { get; set; }

        [Required]
        [StringLength(20, MinimumLength = 10)]
        public string Mobile { get; set; }

        public int Status { get; set; }
        public string? BasketCode { get; set; }

        [StringLength(2000)]
        public string? Tozihat { get; set; }

        [Required]
        [StringLength(100, MinimumLength = 1)]
        public string Ostan { get; set; }

        public string Titles { get; set; }
        public int[] LastCount { get; set; }
        public string BasketDate { get; set; }
        public long TotalPrice { get; set; }
    }
}
