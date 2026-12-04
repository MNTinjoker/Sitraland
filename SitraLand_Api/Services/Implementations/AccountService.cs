using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SitraLand_Api.Data;
using SitraLand_Api.Models.Response;
using SitraLand_Api.Models.UserModels;
using SitraLand_Api.Services.Interfaces;
using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace SitraLand_Api.Services.Implementations
{
    public class AccountService : IAccountService
    {
        private readonly UserManager<ApiUser> _userManager;
        private readonly IAuthService _authService;
        private readonly DatabaseContext _databaseContext;
        private readonly ILogger<AccountService> _logger;
        private readonly IHttpContextAccessor? _httpContextAccessor;

        public AccountService(
            UserManager<ApiUser> userManager,
            IAuthService authService,
            DatabaseContext databaseContext,
            ILogger<AccountService>? logger = null,
            IHttpContextAccessor? httpContextAccessor = null)
        {
            _userManager = userManager;
            _authService = authService;
            _databaseContext = databaseContext;
            _logger = logger ?? NullLogger<AccountService>.Instance;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<ResponseGlobal> SignUp(UserDTO model)
        {
            if (model == null)
                return CreateResponse("اطلاعات ثبت‌نام معتبر نیست.", HttpStatusCode.BadRequest);

            var mobile = IranianMobileNumber.Normalize(model.Mobile);
            var fullName = model.FullName?.Trim();
            if (mobile == null || string.IsNullOrWhiteSpace(fullName) ||
                fullName.Length > 100 || string.IsNullOrEmpty(model.Password))
                return CreateResponse("اطلاعات ثبت‌نام معتبر نیست.", HttpStatusCode.BadRequest);

            if (await _userManager.FindByNameAsync(mobile) != null ||
                await _userManager.Users.AnyAsync(u => u.PhoneNumber == mobile))
                return CreateResponse("This mobile number is already registered", HttpStatusCode.Conflict);

            // Create the account and assign its default role in one transaction. A partially
            // registered account must never be committed without the expected User role.
            await using var transaction = await _databaseContext.Database.BeginTransactionAsync();
            var user = new ApiUser { FullName = fullName, UserName = mobile, PhoneNumber = mobile };
            var createResult = await _userManager.CreateAsync(user, model.Password);
            if (!createResult.Succeeded)
            {
                await transaction.RollbackAsync();
                return new ResponseGlobal
                {
                    Message = "Could not create user",
                    Code = (int)HttpStatusCode.BadRequest,
                    Data = createResult.Errors
                };
            }

            var roleResult = await _userManager.AddToRoleAsync(user, "User");
            if (!roleResult.Succeeded)
            {
                await transaction.RollbackAsync();
                return new ResponseGlobal
                {
                    Message = "Could not assign default user role",
                    Code = (int)HttpStatusCode.Conflict,
                    Data = roleResult.Errors
                };
            }

            await transaction.CommitAsync();
            return CreateResponse("User Created Successfully", HttpStatusCode.OK);
        }

        public async Task<ResponseGlobal> Login(LoginUserDTO model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.Password))
                return CreateResponse("نام کاربری یا رمز عبور نادرست است.", HttpStatusCode.Unauthorized);

            var normalizedMobile = IranianMobileNumber.Normalize(model.UserName);
            if (normalizedMobile == null)
                return CreateResponse("نام کاربری یا رمز عبور نادرست است.", HttpStatusCode.Unauthorized);

            var user = await _authService.ValidateUser(new LoginUserDTO
            {
                UserName = normalizedMobile,
                Password = model.Password,
                RememberMe = model.RememberMe
            });

            if (user == null)
                return CreateResponse("نام کاربری یا رمز عبور نادرست است.", HttpStatusCode.Unauthorized);

            var roles = await _userManager.GetRolesAsync(user);
            if (roles.Count == 0 || !roles.Any(r =>
                    string.Equals(r, "User", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(r, "Admin", StringComparison.OrdinalIgnoreCase)))
                return CreateResponse("حساب کاربری نقش معتبر ندارد. با پشتیبانی تماس بگیرید.", HttpStatusCode.Forbidden);

            var role = roles.Contains("Admin", StringComparer.OrdinalIgnoreCase) ? "Admin" : "User";
            return new ResponseGlobal
            {
                Data = await _authService.CreateToken(),
                Message = role,
                Code = (int)HttpStatusCode.OK
            };
        }

        public async Task<ResponseGlobal> AddRoleToUser(AddRoleToUserModel model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.UserName) || string.IsNullOrWhiteSpace(model.Role))
                return CreateResponse("نام کاربر و نقش الزامی هستند.", HttpStatusCode.BadRequest);

            var normalizedRole = model.Role.Trim().ToUpperInvariant();
            var role = await _databaseContext.Roles.AsNoTracking()
                .FirstOrDefaultAsync(r => r.NormalizedName == normalizedRole);

            if (role == null || string.IsNullOrWhiteSpace(role.Name))
                return CreateResponse("نقش انتخاب‌شده معتبر نیست.", HttpStatusCode.BadRequest);

            var user = await FindUserByLoginAsync(model.UserName);
            if (user == null)
                return CreateResponse("کاربر موردنظر پیدا نشد.", HttpStatusCode.NotFound);

            // Serialize role changes so two concurrent requests cannot demote the
            // remaining administrators at the same time and lock the system out.
            await using var transaction = await _databaseContext.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var currentRoles = await _userManager.GetRolesAsync(user);

            var isCurrentlyAdmin = currentRoles.Any(r => string.Equals(r, "Admin", StringComparison.OrdinalIgnoreCase));
            var isBecomingAdmin = string.Equals(role.Name, "Admin", StringComparison.OrdinalIgnoreCase);
            if (isCurrentlyAdmin && !isBecomingAdmin)
            {
                var administrators = await _userManager.GetUsersInRoleAsync("Admin");
                if (administrators.Count <= 1)
                {
                    await transaction.RollbackAsync();
                    return CreateResponse("امکان حذف دسترسی آخرین مدیر سیستم وجود ندارد.", HttpStatusCode.Conflict);
                }
            }

            if (currentRoles.Count > 0)
            {
                var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);
                if (!removeResult.Succeeded)
                {
                    await transaction.RollbackAsync();
                    return new ResponseGlobal { Message = "امکان به‌روزرسانی نقش کاربر وجود ندارد.", Code = (int)HttpStatusCode.Conflict, Data = removeResult.Errors };
                }
            }

            var addResult = await _userManager.AddToRoleAsync(user, role.Name);
            if (!addResult.Succeeded)
            {
                await transaction.RollbackAsync();
                return new ResponseGlobal { Message = "امکان به‌روزرسانی نقش کاربر وجود ندارد.", Code = (int)HttpStatusCode.Conflict, Data = addResult.Errors };
            }

            // Invalidate every JWT issued before this role change.
            var stampResult = await _userManager.UpdateSecurityStampAsync(user);
            if (!stampResult.Succeeded)
            {
                await transaction.RollbackAsync();
                return new ResponseGlobal { Message = "امکان به‌روزرسانی نشست‌های امنیتی کاربر وجود ندارد.", Code = (int)HttpStatusCode.Conflict, Data = stampResult.Errors };
            }

            await transaction.CommitAsync();
            LogSecurityAudit("UserRoleChanged", user);
            return CreateResponse("Success", HttpStatusCode.OK);
        }

        public async Task<ResponseGlobal> AdminResetPassword(AdminResetPasswordDTO model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.UserName) || string.IsNullOrEmpty(model.NewPassword))
                return CreateResponse("اطلاعات تغییر رمز عبور معتبر نیست.", HttpStatusCode.BadRequest);

            var user = await FindUserByLoginAsync(model.UserName);
            if (user == null)
                return CreateResponse("کاربر موردنظر پیدا نشد.", HttpStatusCode.NotFound);

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var resetResult = await _userManager.ResetPasswordAsync(user, token, model.NewPassword);
            if (!resetResult.Succeeded)
            {
                return new ResponseGlobal
                {
                    Message = "رمز عبور با سیاست امنیتی سایت مطابقت ندارد.",
                    Code = (int)HttpStatusCode.BadRequest,
                    Data = resetResult.Errors.Select(e => e.Description).ToArray()
                };
            }

            LogSecurityAudit("AdminPasswordReset", user);
            return CreateResponse("رمز عبور کاربر با موفقیت تغییر کرد.", HttpStatusCode.OK);
        }

        public async Task<ResponseGlobal> GetRoleBasedUsers(string role)
        {
            var result = new ResponseGlobal();
            var users = await _userManager.GetUsersInRoleAsync(role);
            result.Message = "success";
            result.Code = (int)HttpStatusCode.OK;
            result.Data = users.Select(u => new
            {
                FullName = string.IsNullOrWhiteSpace(u.FullName) ? u.UserName : u.FullName,
                u.UserName,
                u.PhoneNumber
            }).ToList();
            return result;
        }

        public async Task<ResponseGlobal> GetRoles()
        {
            var result = new ResponseGlobal
            {
                Message = "success",
                Code = (int)HttpStatusCode.OK,
                Data = await _databaseContext.Roles.AsNoTracking().ToListAsync()
            };
            return result;
        }

        private async Task<ApiUser?> FindUserByLoginAsync(string userNameOrMobile)
        {
            var login = userNameOrMobile?.Trim();
            if (string.IsNullOrEmpty(login)) return null;
            var normalized = IranianMobileNumber.Normalize(login) ?? login;
            return await _userManager.FindByNameAsync(normalized) ??
                   await _userManager.Users.FirstOrDefaultAsync(u => u.PhoneNumber == normalized);
        }

        private void LogSecurityAudit(string action, ApiUser targetUser)
        {
            var principal = _httpContextAccessor?.HttpContext?.User;
            var actorUserId = principal?.FindFirstValue(ClaimTypes.NameIdentifier) ?? "legacy-token-without-user-id";
            var traceId = _httpContextAccessor?.HttpContext?.TraceIdentifier ?? "unavailable";

            _logger.LogWarning(
                "Security audit event {Action}. ActorUserId={ActorUserId}, TargetUserId={TargetUserId}, TraceId={TraceId}",
                action,
                actorUserId,
                targetUser.Id,
                traceId);
        }

        private static ResponseGlobal CreateResponse(string message, HttpStatusCode code) =>
            new() { Message = message, Code = (int)code };
    }
}
