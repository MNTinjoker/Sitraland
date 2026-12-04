using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SitraLand_Api.Data;
using SitraLand_Api.Models.UserModels;
using SitraLand_Api.Services.Interfaces;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace SitraLand_Api.Services.Implementations
{
    public class AuthService : IAuthService
    {
        internal const string DefaultIssuer = "https://www.sitraland.com";
        internal const string DefaultAudience = "https://www.sitraland.com/api";
        private readonly UserManager<ApiUser> _userManager;
        private readonly IConfiguration _configuration;
        private ApiUser _user;

        public AuthService(UserManager<ApiUser> userManager, IConfiguration configuration)
        {
            _userManager = userManager;
            _configuration = configuration;
        }

        public async Task<string> CreateToken()
        {
            var signingCredentials = GetSigningCredentials();
            var claims = await GetClaims();
            var tokenOptions = GenerateTokenOptions(signingCredentials, claims);
            return new JwtSecurityTokenHandler().WriteToken(tokenOptions);
        }

        internal SecurityToken GenerateTokenOptions(SigningCredentials signingCredentials, List<Claim> claims)
        {
            var jwtSettings = _configuration.GetSection("Jwt");
            var expiration = DateTime.UtcNow.AddDays(Convert.ToDouble(jwtSettings.GetSection("lifetime").Value));
            var issuer = jwtSettings["Issuer"];
            var audience = jwtSettings["Audience"];
            if (string.IsNullOrWhiteSpace(issuer)) issuer = DefaultIssuer;
            if (string.IsNullOrWhiteSpace(audience)) audience = DefaultAudience;

            return new JwtSecurityToken(issuer: issuer, audience: audience, claims: claims,
                expires: expiration, signingCredentials: signingCredentials);
        }

        private async Task<List<Claim>> GetClaims()
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.Name, _user.UserName),
                new(ClaimTypes.NameIdentifier, _user.Id)
            };
            var roles = await _userManager.GetRolesAsync(_user);
            foreach (var role in roles) claims.Add(new Claim(ClaimTypes.Role, role));

            // Bind newly issued sessions to the user's current Identity security stamp.
            var securityStamp = await _userManager.GetSecurityStampAsync(_user);
            if (!string.IsNullOrWhiteSpace(securityStamp))
                claims.Add(new Claim(new IdentityOptions().ClaimsIdentity.SecurityStampClaimType, securityStamp));

            return claims;
        }

        private SigningCredentials GetSigningCredentials()
        {
            var key = _configuration.GetSection("Jwt").GetSection("Key").Value;
            var secret = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
            return new SigningCredentials(secret, SecurityAlgorithms.HmacSha256);
        }

        public async Task<ApiUser?> ValidateUser(LoginUserDTO model)
        {
            var input = model.UserName?.Trim() ?? string.Empty;
            var normalized = IranianMobileNumber.Normalize(input);
            var candidates = new List<string>();
            if (normalized != null)
            {
                candidates.Add(normalized);
                candidates.Add(normalized[1..]);
                candidates.Add("98" + normalized[1..]);
                candidates.Add("0098" + normalized[1..]);
            }
            candidates.Add(input);

            foreach (var candidate in candidates.Distinct())
            {
                _user = await _userManager.FindByNameAsync(candidate);
                if (_user != null) break;
            }

            // Preserve sign-in compatibility for legacy accounts whose user name was
            // stored as a display name and whose phone number is the login identifier.
            if (_user == null)
            {
                foreach (var candidate in candidates.Distinct())
                {
                    _user = await _userManager.Users.FirstOrDefaultAsync(u => u.PhoneNumber == candidate);
                    if (_user != null) break;
                }
            }

            if (_user == null)
                return null;

            // Older accounts may have been created before lockout was enabled.
            // Opt them into the current policy on their next authentication attempt.
            if (!await _userManager.GetLockoutEnabledAsync(_user))
            {
                var enableLockoutResult = await _userManager.SetLockoutEnabledAsync(_user, true);
                if (!enableLockoutResult.Succeeded)
                    return null;
            }

            // Enforce account-level lockout in addition to the IP-based endpoint rate limit.
            if (await _userManager.IsLockedOutAsync(_user))
                return null;

            if (await _userManager.CheckPasswordAsync(_user, model.Password))
            {
                await _userManager.ResetAccessFailedCountAsync(_user);
                return _user;
            }

            await _userManager.AccessFailedAsync(_user);
            return null;
        }
    }
}
