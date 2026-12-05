using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using SitraLand_Api.Data;
using SitraLand_Api.Models.UserModels;
using SitraLand_Api.Services.Implementations;

namespace SitraLand_Api.Tests;

public class AdminPasswordResetTests
{
    private const string InitialPassword = "Initial" + "Pass" + "123";
    private const string ReplacementPassword = "Changed" + "Pass" + "456";

    private static ServiceProvider CreateProvider(DatabaseContext database)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection();
        services.AddIdentityCore<ApiUser>(options =>
        {
            options.Password.RequiredLength = 8;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = false;
        })
        .AddRoles<IdentityRole>()
        .AddEntityFrameworkStores<DatabaseContext>()
        .AddDefaultTokenProviders();
        services.AddSingleton(database);
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task AdminResetPassword_ChangesPasswordAndInvalidatesExistingSecurityStamp()
    {
        using var database = new TestDatabase();
        using var provider = CreateProvider(database.Context);
        var userManager = provider.GetRequiredService<UserManager<ApiUser>>();
        var user = new ApiUser { UserName = "09120000123", PhoneNumber = "09120000123" };
        Assert.True((await userManager.CreateAsync(user, InitialPassword)).Succeeded);
        Assert.True((await userManager.AddToRoleAsync(user, "User")).Succeeded);
        var oldStamp = await userManager.GetSecurityStampAsync(user);
        var service = new AccountService(userManager, null!, database.Context);

        var response = await service.AdminResetPassword(new AdminResetPasswordDTO
        {
            UserName = user.UserName!,
            NewPassword = ReplacementPassword
        });

        Assert.Equal(200, response.Code);
        var refreshedUser = await userManager.FindByNameAsync(user.UserName!);
        Assert.NotNull(refreshedUser);
        Assert.True(await userManager.CheckPasswordAsync(refreshedUser, ReplacementPassword));
        Assert.False(await userManager.CheckPasswordAsync(refreshedUser, InitialPassword));
        Assert.NotEqual(oldStamp, await userManager.GetSecurityStampAsync(refreshedUser));
    }

    [Fact]
    public async Task AdminResetPassword_RejectsWeakPasswordWithoutChangingCurrentPassword()
    {
        using var database = new TestDatabase();
        using var provider = CreateProvider(database.Context);
        var userManager = provider.GetRequiredService<UserManager<ApiUser>>();
        var user = new ApiUser { UserName = "09120000124", PhoneNumber = "09120000124" };
        Assert.True((await userManager.CreateAsync(user, InitialPassword)).Succeeded);
        var service = new AccountService(userManager, null!, database.Context);

        var response = await service.AdminResetPassword(new AdminResetPasswordDTO
        {
            UserName = user.UserName!,
            NewPassword = "weak"
        });

        Assert.Equal(400, response.Code);
        Assert.True(await userManager.CheckPasswordAsync(user, InitialPassword));
        Assert.False(await userManager.CheckPasswordAsync(user, "weak"));
    }

    [Fact]
    public async Task AdminResetPassword_ReturnsNotFoundForUnknownUser()
    {
        using var database = new TestDatabase();
        using var provider = CreateProvider(database.Context);
        var userManager = provider.GetRequiredService<UserManager<ApiUser>>();
        var service = new AccountService(userManager, null!, database.Context);

        var response = await service.AdminResetPassword(new AdminResetPasswordDTO
        {
            UserName = "09129999999",
            NewPassword = ReplacementPassword
        });

        Assert.Equal(404, response.Code);
    }
}
