using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SitraLand_Api.Data;
using SitraLand_Api.Models.Response;
using SitraLand_Api.Models.UserModels;
using SitraLand_Api.Services.Interfaces;
using System.Net;

namespace SitraLand_Api.Services.Implementations
{
    public class AccountService : IAccountService
    {
        private readonly UserManager<ApiUser> _userManager;
        private readonly IAuthService _authService;
        private ApiUser _user;
        private readonly DatabaseContext _databaseContext;

        public AccountService(UserManager<ApiUser> userManager, IAuthService authService, DatabaseContext databaseContext)
        {
            _userManager = userManager;
            _authService = authService;
            _databaseContext = databaseContext;
        }

        public async Task<ResponseGlobal> SignUp(UserDTO model)
        {
            var response = new ResponseGlobal();

            if (model == null || string.IsNullOrWhiteSpace(model.Mobile) || string.IsNullOrWhiteSpace(model.Password))
            {
                response.Message = "Model User Is Not Valid";
                response.Code = (int)HttpStatusCode.BadRequest;
                return response;
            }

            var mobile = model.Mobile.Trim();

            if (await _userManager.FindByNameAsync(mobile) != null ||
                await _userManager.Users.AnyAsync(u => u.PhoneNumber == mobile))
            {
                response.Message = "This mobile number is already registered";
                response.Code = (int)HttpStatusCode.Conflict;
                return response;
            }

            var user = new ApiUser();
            // The mobile number is the login identifier; the full name is only a display value.
            user.UserName = mobile;
            user.PhoneNumber = mobile;

            var result = await _userManager.CreateAsync(user, model.Password);

            if (!result.Succeeded)
            {
                response.Message = "Could not create user";
                response.Data = result.Errors;
                return response;
            }

            _user = await _userManager.FindByNameAsync(user.UserName);
            await _userManager.AddToRoleAsync(_user, "User");

            response.Message = "User Created Successfully";
            response.Code = (int)HttpStatusCode.OK;
            return response;
        }

        public async Task<ResponseGlobal> Login(LoginUserDTO model)
        {
            var result = new ResponseGlobal();

            _user = await _authService.ValidateUser(model);
            if (_user == null)
            {
                result.Message = "Dont Have Access";
                result.Code = (int)HttpStatusCode.Unauthorized;
                return result;
            }

            var roles = await _userManager.GetRolesAsync(_user);
            var role = roles.FirstOrDefault() ?? "User";

            result.Data = await _authService.CreateToken();
            result.Message = role;
            result.Code = (int)HttpStatusCode.OK;
            return result;
        }

        public async Task<ResponseGlobal> AddRoleToUser(AddRoleToUserModel model)
        {
            var result = new ResponseGlobal();

            if (model == null || string.IsNullOrWhiteSpace(model.UserName) || string.IsNullOrWhiteSpace(model.Role))
            {
                result.Message = "نام کاربر و نقش الزامی هستند.";
                result.Code = (int)HttpStatusCode.BadRequest;
                return result;
            }

            var requestedRole = model.Role.Trim();
            var normalizedRole = requestedRole.ToUpperInvariant();

            // Validate the target role before removing any existing role from the user.
            // This also prevents arbitrary role names from being introduced through this endpoint.
            var role = await _databaseContext.Roles
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.NormalizedName == normalizedRole);

            if (role == null || string.IsNullOrWhiteSpace(role.Name))
            {
                result.Message = "نقش انتخاب‌شده معتبر نیست.";
                result.Code = (int)HttpStatusCode.BadRequest;
                return result;
            }

            _user = await FindUserByLoginAsync(model.UserName);
            if (_user == null)
            {
                result.Message = "کاربر موردنظر پیدا نشد.";
                result.Code = (int)HttpStatusCode.NotFound;
                return result;
            }

            // Keep role removal and assignment atomic. If Identity rejects the new role,
            // the transaction rolls back and the user's previous role remains intact.
            await using var transaction = await _databaseContext.Database.BeginTransactionAsync();

            var currentRoles = await _userManager.GetRolesAsync(_user);
            if (currentRoles.Count > 0)
            {
                var removeResult = await _userManager.RemoveFromRolesAsync(_user, currentRoles);
                if (!removeResult.Succeeded)
                {
                    await transaction.RollbackAsync();
                    result.Message = "امکان به‌روزرسانی نقش کاربر وجود ندارد.";
                    result.Code = (int)HttpStatusCode.Conflict;
                    result.Data = removeResult.Errors;
                    return result;
                }
            }

            var addResult = await _userManager.AddToRoleAsync(_user, role.Name);
            if (!addResult.Succeeded)
            {
                await transaction.RollbackAsync();
                result.Message = "امکان به‌روزرسانی نقش کاربر وجود ندارد.";
                result.Code = (int)HttpStatusCode.Conflict;
                result.Data = addResult.Errors;
                return result;
            }

            await transaction.CommitAsync();

            result.Message = "Success";
            result.Code = (int)HttpStatusCode.OK;
            return result;
        }

        public async Task<ResponseGlobal> GetRoleBasedUsers(string role)
        {
            var result = new ResponseGlobal();

            var users = await _userManager.GetUsersInRoleAsync(role);
            var userWithRole = users.Select(u => new
            {
                u.UserName,
                u.PhoneNumber
            }).ToList();

            result.Message = "success";
            result.Code = (int)HttpStatusCode.OK;
            result.Data = userWithRole;
            return result;
        }

        public async Task<ResponseGlobal> GetRoles()
        {
            var result = new ResponseGlobal();

            var roles = await _databaseContext.Roles.AsNoTracking().ToListAsync();
            result.Message = "success";
            result.Code = (int)HttpStatusCode.OK;
            result.Data = roles;
            return result;
        }

        private async Task<ApiUser?> FindUserByLoginAsync(string userNameOrMobile)
        {
            var login = userNameOrMobile?.Trim();
            if (string.IsNullOrEmpty(login))
            {
                return null;
            }

            return await _userManager.FindByNameAsync(login) ??
                   await _userManager.Users.FirstOrDefaultAsync(u => u.PhoneNumber == login);
        }
    }
}
