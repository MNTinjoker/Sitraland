using System.ComponentModel.DataAnnotations;

namespace SitraLand_Api.Models.UserModels
{
    public class AddRoleToUserModel
    {
        [Required]
        [StringLength(100, MinimumLength = 1)]
        public string UserName { get; set; } = string.Empty;

        [Required]
        [StringLength(50, MinimumLength = 1)]
        public string Role { get; set; } = string.Empty;
    }
}
