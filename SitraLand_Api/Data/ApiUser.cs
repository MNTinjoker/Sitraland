using Microsoft.AspNetCore.Identity;

namespace SitraLand_Api.Data
{
    public class ApiUser : IdentityUser
    {
        public string? FullName { get; set; }
    }
}