using System.ComponentModel.DataAnnotations;

namespace SitraLand_Api.Models.UserModels
{
    public class AdminResetPasswordDTO
    {
        [Required]
        [StringLength(100, MinimumLength = 10)]
        public string UserName { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 6)]
        public string NewPassword { get; set; } = string.Empty;
    }
}
