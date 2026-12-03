using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using SitraLand_Api.Data;
using SitraLand_Api.Models.UserModels;
using SitraLand_Api.Services.Implementations;

namespace SitraLand_Api.Tests;

public class AccountFullNameTests
{
    [Fact]
    public async Task SignUp_PersistsFullName_AndUserListReturnsIt()
    {
        using var database = new TestDatabase();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddIdentityCore<ApiUser>(options =>
            {
                options.Password.RequiredLength = 6;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<DatabaseContext>();
        services.AddSingleton(database.Context);

        using var provider = services.BuildServiceProvider();
        var userManager = provider.GetRequiredService<UserManager<ApiUser>>();
        var accountService = new AccountService(userManager, null!, database.Context);

        var response = await accountService.SignUp(new UserDTO
        {
            FullName = "  نام آزمایشی  ",
            Mobile = "09120000009",
            Password = "StrongPass123"
        });

        Assert.Equal(200, response.Code);

        var savedUser = await userManager.FindByNameAsync("09120000009");
        Assert.NotNull(savedUser);
        Assert.Equal("نام آزمایشی", savedUser.FullName);

        var usersResponse = await accountService.GetRoleBasedUsers("User");
        Assert.Equal(200, usersResponse.Code);
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(usersResponse.Data));
        var listedUser = Assert.Single(json.RootElement.EnumerateArray());
        Assert.Equal("نام آزمایشی", listedUser.GetProperty("FullName").GetString());
        Assert.Equal("09120000009", listedUser.GetProperty("UserName").GetString());
    }

    [Fact]
    public async Task UserList_UsesUsernameWhenLegacyFullNameIsMissing()
    {
        using var database = new TestDatabase();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddIdentityCore<ApiUser>(options =>
            {
                options.Password.RequiredLength = 6;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<DatabaseContext>();
        services.AddSingleton(database.Context);

        using var provider = services.BuildServiceProvider();
        var userManager = provider.GetRequiredService<UserManager<ApiUser>>();
        var legacyUser = new ApiUser
        {
            UserName = "09120000010",
            PhoneNumber = "09120000010"
        };
        var create = await userManager.CreateAsync(legacyUser, "StrongPass123");
        Assert.True(create.Succeeded);
        var role = await userManager.AddToRoleAsync(legacyUser, "User");
        Assert.True(role.Succeeded);

        var accountService = new AccountService(userManager, null!, database.Context);
        var usersResponse = await accountService.GetRoleBasedUsers("User");

        using var json = JsonDocument.Parse(JsonSerializer.Serialize(usersResponse.Data));
        var listedUser = Assert.Single(json.RootElement.EnumerateArray());
        Assert.Equal("09120000010", listedUser.GetProperty("FullName").GetString());
    }
}