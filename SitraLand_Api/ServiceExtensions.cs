using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Security.Claims;
using SitraLand_Api.Data;
using System.Text;

namespace SitraLand_Api
{
    public static class ServiceExtensions
    {
        public static void ConfigureIdentity(this IServiceCollection services)
        {
            var builder = services.AddIdentityCore<ApiUser>(options =>
            {
                options.Password.RequiredLength = 6;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;
                options.User.RequireUniqueEmail = false;

                // Lock an account after repeated invalid passwords, even if an attacker
                // distributes attempts across multiple IP addresses.
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            });

            builder = new IdentityBuilder(builder.UserType, typeof(IdentityRole), services);
            builder.AddEntityFrameworkStores<DatabaseContext>().AddDefaultTokenProviders();
        }

        public static void ConfigureJWT(this IServiceCollection services, IConfiguration configuration)
        {
            var jwtSettings = configuration.GetSection("Jwt");
            var key = jwtSettings.GetSection("Key").Value;
            var issuer = string.IsNullOrWhiteSpace(jwtSettings["Issuer"])
                ? SitraLand_Api.Services.Implementations.AuthService.DefaultIssuer
                : jwtSettings["Issuer"]!;
            var audience = string.IsNullOrWhiteSpace(jwtSettings["Audience"])
                ? SitraLand_Api.Services.Implementations.AuthService.DefaultAudience
                : jwtSettings["Audience"]!;
            services.AddAuthentication(o =>
            {
                o.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                o.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            }).AddJwtBearer(o =>
            {
                o.TokenValidationParameters = CreateTokenValidationParameters(key, issuer, audience);
                o.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var userManager = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApiUser>>();
                        if (context.Principal == null ||
                            !await IsTokenCurrentAsync(context.Principal, userManager))
                        {
                            context.Fail("The account session is no longer valid.");
                        }
                    }
                };
            });
        }

        internal static async Task<bool> IsTokenCurrentAsync(
            ClaimsPrincipal principal,
            UserManager<ApiUser> userManager)
        {
            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return false;

            var user = await userManager.FindByIdAsync(userId);
            if (user == null)
                return false;

            // Always compare role claims with the current database roles. This also
            // protects legacy tokens that predate security-stamp claims.
            var tokenRoles = principal.FindAll(ClaimTypes.Role)
                .Select(claim => claim.Value)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var currentRoles = (await userManager.GetRolesAsync(user))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            if (!tokenRoles.SetEquals(currentRoles))
                return false;

            // Legacy tokens without a stamp remain valid until expiry for compatibility.
            // New tokens carry the stamp and are revoked after password or role changes.
            var stampClaimType = new IdentityOptions().ClaimsIdentity.SecurityStampClaimType;
            var tokenStamp = principal.FindFirst(stampClaimType)?.Value;
            if (string.IsNullOrWhiteSpace(tokenStamp))
                return true;

            var currentStamp = await userManager.GetSecurityStampAsync(user);
            return !string.IsNullOrWhiteSpace(currentStamp) &&
                   string.Equals(tokenStamp, currentStamp, StringComparison.Ordinal);
        }

        internal static TokenValidationParameters CreateTokenValidationParameters(
            string key,
            string? issuer = null,
            string? audience = null)
        {
            var expectedIssuer = string.IsNullOrWhiteSpace(issuer)
                ? SitraLand_Api.Services.Implementations.AuthService.DefaultIssuer
                : issuer.Trim();
            var expectedAudience = string.IsNullOrWhiteSpace(audience)
                ? SitraLand_Api.Services.Implementations.AuthService.DefaultAudience
                : audience.Trim();

            return new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = expectedIssuer,
                // Existing installations may still have unexpired tokens issued before
                // issuer/audience claims were configured. Keep those legacy tokens valid,
                // but reject any token that supplies a different issuer.
                IssuerValidator = (tokenIssuer, _, _) =>
                {
                    if (string.IsNullOrWhiteSpace(tokenIssuer))
                        return expectedIssuer;

                    if (!string.Equals(tokenIssuer, expectedIssuer, StringComparison.Ordinal))
                        throw new SecurityTokenInvalidIssuerException("The token issuer is not trusted.");

                    return tokenIssuer;
                },
                ValidateAudience = true,
                ValidAudience = expectedAudience,
                // Legacy tokens without an aud claim remain compatible until expiry.
                // When an audience is present, it must match this API exactly.
                AudienceValidator = (tokenAudiences, _, _) =>
                {
                    var suppliedAudiences = tokenAudiences?.ToArray() ?? Array.Empty<string>();
                    return suppliedAudiences.Length == 0 ||
                           suppliedAudiences.Contains(expectedAudience, StringComparer.Ordinal);
                },
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                RequireExpirationTime = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key))
            };
        }

        public static void ConfigureSwagger(this IServiceCollection services)
        {
            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "Sitraland Api Project.", Version = "v1", Description = "Sitraland Api.",
                    Contact = new OpenApiContact { Name = "Nima" },
                });
                c.ResolveConflictingActions(apiDescriptions => apiDescriptions.First());
                c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization", Type = SecuritySchemeType.ApiKey, Scheme = "Bearer",
                    BearerFormat = "JWT", In = ParameterLocation.Header,
                    Description = "Enter the JWT token, prefixed with 'Bearer '."
                });
                c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
                {
                    { new OpenApiSecuritySchemeReference("Bearer", document), Array.Empty<string>().ToList() }
                });
            });
        }
    }
}
