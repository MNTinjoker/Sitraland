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

        // Canonical validation is performed after Persian/Arabic digit normalization.
        [Required]
        [StringLength(20, MinimumLength = 10)]
        public string Mobile { get; set; } = string.Empty;
    }
}
