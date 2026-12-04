using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using SitraLand_Api;
using SitraLand_Api.Data;

namespace SitraLand_Api.Tests;

public class JwtSessionRevocationTests
{
    [Fact]
    public async Task IsTokenCurrentAsync_AcceptsNewTokenWithCurrentSecurityStampAndRoles()
    {
        using var database = new TestDatabase();
        var (provider, userManager) = CreateServices(database.Context);
        using (provider)
        {
            var user = await CreateUser(database.Context, userManager, "09120000011", "User");
            var stamp = await userManager.GetSecurityStampAsync(user);
            var principal = CreatePrincipal(user.Id, ["User"], stamp);

            Assert.True(await ServiceExtensions.IsTokenCurrentAsync(principal, userManager));
        }
    }

    [Fact]
    public async Task IsTokenCurrentAsync_RejectsTokenAfterPasswordResetChangesSecurityStamp()
    {
        using var database = new TestDatabase();
        var (provider, userManager) = CreateServices(database.Context);
        using (provider)
        {
            var user = await CreateUser(database.Context, userManager, "09120000012", "User");
            var oldStamp = await userManager.GetSecurityStampAsync(user);
            var principal = CreatePrincipal(user.Id, ["User"], oldStamp);

            var resetToken = await userManager.GeneratePasswordResetTokenAsync(user);
            var resetResult = await userManager.ResetPasswordAsync(user, resetToken, "NewPassword123");
            Assert.True(resetResult.Succeeded);

            Assert.False(await ServiceExtensions.IsTokenCurrentAsync(principal, userManager));
        }
    }

    [Fact]
    public async Task IsTokenCurrentAsync_RejectsLegacyTokenWhenCurrentRolesHaveChanged()
    {
        using var database = new TestDatabase();
        var (provider, userManager) = CreateServices(database.Context);
        using (provider)
        {
            var user = await CreateUser(database.Context, userManager, "09120000013", "Admin");
            var legacyPrincipal = CreatePrincipal(user.Id, ["Admin"], securityStamp: null);

            database.Context.UserRoles.RemoveRange(
                database.Context.UserRoles.Where(userRole => userRole.UserId == user.Id));
            database.Context.UserRoles.Add(new IdentityUserRole<string>
            {
                UserId = user.Id,
                RoleId = "1"
            });
            await database.Context.SaveChangesAsync();

            Assert.False(await ServiceExtensions.IsTokenCurrentAsync(legacyPrincipal, userManager));
        }
    }

    [Fact]
    public async Task IsTokenCurrentAsync_KeepsLegacyTokenWhenRolesAreUnchanged()
    {
        using var database = new TestDatabase();
        var (provider, userManager) = CreateServices(database.Context);
        using (provider)
        {
            var user = await CreateUser(database.Context, userManager, "09120000014", "User");
            var legacyPrincipal = CreatePrincipal(user.Id, ["User"], securityStamp: null);

            Assert.True(await ServiceExtensions.IsTokenCurrentAsync(legacyPrincipal, userManager));
        }
    }

    private static ClaimsPrincipal CreatePrincipal(string userId, string[] roles, string? securityStamp)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId)
        };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));
        if (!string.IsNullOrWhiteSpace(securityStamp))
            claims.Add(new Claim(new IdentityOptions().ClaimsIdentity.SecurityStampClaimType, securityStamp));

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer"));
    }

    private static async Task<ApiUser> CreateUser(DatabaseContext database, UserManager<ApiUser> userManager, string mobile, string role)
    {
        var user = new ApiUser { UserName = mobile, PhoneNumber = mobile };
        var createResult = await userManager.CreateAsync(user, "CorrectPass123");
        Assert.True(createResult.Succeeded);

        database.UserRoles.Add(new IdentityUserRole<string>
        {
            UserId = user.Id,
            RoleId = role == "Admin" ? "2" : "1"
        });
        await database.SaveChangesAsync();
        return user;
    }

    private static (ServiceProvider Provider, UserManager<ApiUser> UserManager) CreateServices(DatabaseContext databaseContext)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection();
        services.AddIdentityCore<ApiUser>(options =>
            {
                options.Password.RequireNonAlphanumeric = false;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<DatabaseContext>()
            .AddDefaultTokenProviders();
        services.AddSingleton(databaseContext);

        var provider = services.BuildServiceProvider();
        return (provider, provider.GetRequiredService<UserManager<ApiUser>>());
    }
}
