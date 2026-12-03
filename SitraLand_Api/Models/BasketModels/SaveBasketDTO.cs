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

        [Required]
        [RegularExpression("^[0-9]{10}$", ErrorMessage = "National code must contain exactly 10 digits")]
        public string NationalCode { get; set; }

        [Required]
        public Guid? RequestId { get; set; }

        [Required]
        [MinLength(1)]
        [MaxLength(100)]
        public int[] Count { get; set; }

        [Required]
        [MinLength(1)]
        [MaxLength(100)]
        public int[] ProductId { get; set; }

        [Required]
        [RegularExpression("^09[0-9]{9}$", ErrorMessage = "Mobile must be an 11-digit Iranian mobile number starting with 09")]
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
