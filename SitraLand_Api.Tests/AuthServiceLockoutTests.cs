using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SitraLand_Api.Data;
using SitraLand_Api.Models.UserModels;
using SitraLand_Api.Services.Implementations;

namespace SitraLand_Api.Tests;

public class AuthServiceLockoutTests
{
    [Fact]
    public async Task ValidateUser_LocksAccountAfterFiveInvalidPasswords()
    {
        using var database = new TestDatabase();
        var (provider, userManager, authService) = CreateServices(database.Context);
        using (provider)
        {
            var user = new ApiUser { UserName = "09123456789", PhoneNumber = "09123456789" };
            var createResult = await userManager.CreateAsync(user, "CorrectPass123");
            Assert.True(createResult.Succeeded);

            for (var attempt = 0; attempt < 5; attempt++)
            {
                var result = await authService.ValidateUser(new LoginUserDTO
                {
                    UserName = user.UserName!,
                    Password = "WrongPass123"
                });
                Assert.Null(result);
            }

            Assert.True(await userManager.IsLockedOutAsync(user));

            var correctPasswordResult = await authService.ValidateUser(new LoginUserDTO
            {
                UserName = user.UserName!,
                Password = "CorrectPass123"
            });
            Assert.Null(correctPasswordResult);
        }
    }

    [Fact]
    public async Task ValidateUser_EnablesLockoutForLegacyAccounts()
    {
        using var database = new TestDatabase();
        var (provider, userManager, authService) = CreateServices(database.Context);
        using (provider)
        {
            var user = new ApiUser { UserName = "09123456787", PhoneNumber = "09123456787" };
            var createResult = await userManager.CreateAsync(user, "CorrectPass123");
            Assert.True(createResult.Succeeded);

            var disableLockoutResult = await userManager.SetLockoutEnabledAsync(user, false);
            Assert.True(disableLockoutResult.Succeeded);
            Assert.False(await userManager.GetLockoutEnabledAsync(user));

            for (var attempt = 0; attempt < 5; attempt++)
            {
                var result = await authService.ValidateUser(new LoginUserDTO
                {
                    UserName = user.UserName!,
                    Password = "WrongPass123"
                });
                Assert.Null(result);
            }

            Assert.True(await userManager.GetLockoutEnabledAsync(user));
            Assert.True(await userManager.IsLockedOutAsync(user));
        }
    }

    [Fact]
    public async Task ValidateUser_ResetsFailedCountAfterSuccessfulLogin()
    {
        using var database = new TestDatabase();
        var (provider, userManager, authService) = CreateServices(database.Context);
        using (provider)
        {
            var user = new ApiUser { UserName = "09123456788", PhoneNumber = "09123456788" };
            var createResult = await userManager.CreateAsync(user, "CorrectPass123");
            Assert.True(createResult.Succeeded);

            for (var attempt = 0; attempt < 2; attempt++)
            {
                await authService.ValidateUser(new LoginUserDTO
                {
                    UserName = user.UserName!,
                    Password = "WrongPass123"
                });
            }

            var result = await authService.ValidateUser(new LoginUserDTO
            {
                UserName = user.UserName!,
                Password = "CorrectPass123"
            });

            Assert.NotNull(result);
            Assert.Equal(0, await userManager.GetAccessFailedCountAsync(user));
        }
    }

    private static (ServiceProvider Provider, UserManager<ApiUser> UserManager, AuthService AuthService)
        CreateServices(DatabaseContext databaseContext)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddIdentityCore<ApiUser>(options =>
        {
            options.Password.RequiredLength = 6;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = false;
            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        })
        .AddRoles<IdentityRole>()
        .AddEntityFrameworkStores<DatabaseContext>();

        services.AddSingleton(databaseContext);
        var provider = services.BuildServiceProvider();
        var userManager = provider.GetRequiredService<UserManager<ApiUser>>();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(Array.Empty<KeyValuePair<string, string?>>()).Build();
        var authService = new AuthService(userManager, configuration);

        return (provider, userManager, authService);
    }
}
