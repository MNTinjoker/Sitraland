using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SitraLand_Api.Models.UserModels;
using SitraLand_Api.Services.Interfaces;

namespace SitraLand_Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AccountController : ControllerBase
    {
        private readonly IAccountService _accountService;

        public AccountController(IAccountService accountService) { _accountService = accountService; }

        [HttpPost("signUp")]
        [EnableRateLimiting("auth-signup")]
        public async Task<IActionResult> SignUp(UserDTO model) =>
            Ok(await _accountService.SignUp(model));

        [HttpPost("login")]
        [EnableRateLimiting("auth-login")]
        public async Task<IActionResult> Login(LoginUserDTO model) =>
            Ok(await _accountService.Login(model));

        [HttpPost("addRoleToUser")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AddRoleToUser(AddRoleToUserModel model) =>
            Ok(await _accountService.AddRoleToUser(model));

        [HttpPost("adminResetPassword")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AdminResetPassword(AdminResetPasswordDTO model) =>
            Ok(await _accountService.AdminResetPassword(model));

        [HttpGet("GetRoleBasedUsers/{role}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetRoleBasedUsers(string role) =>
            Ok(await _accountService.GetRoleBasedUsers(role));

        [HttpGet("getRoles")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetRoles() =>
            Ok(await _accountService.GetRoles());
    }
}
