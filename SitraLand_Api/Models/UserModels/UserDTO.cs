using System.ComponentModel.DataAnnotations;

namespace SitraLand_Api.Models.UserModels
{
    public class UserDTO
    {
        [Required]
        [StringLength(100, MinimumLength = 1)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 6)]
        public string Password { get; set; } = string.Empty;

        [Required]
        [RegularExpression(@"^(09\d{9}|9\d{9}|989\d{9}|00989\d{9})$", ErrorMessage = "شماره موبایل معتبر نیست.")]
        public string Mobile { get; set; } = string.Empty;
    }
}
