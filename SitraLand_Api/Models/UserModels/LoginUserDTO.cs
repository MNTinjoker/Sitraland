using System.ComponentModel.DataAnnotations;

namespace SitraLand_Api.Models.UserModels
{
    public class LoginUserDTO
    {
        [Required]
        [StringLength(30, MinimumLength = 10)]
        public string UserName { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 1)]
        public string Password { get; set; } = string.Empty;

        public bool RememberMe { get; set; }
    }
}
