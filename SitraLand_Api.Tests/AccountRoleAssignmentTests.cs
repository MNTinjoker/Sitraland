using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using SitraLand_Api.Data;
using SitraLand_Api.Models.UserModels;
using SitraLand_Api.Services.Implementations;

namespace SitraLand_Api.Tests;

public class AccountRoleAssignmentTests
{
    [Fact]
    public async Task AddRoleToUser_InvalidRole_DoesNotRemoveExistingRole()
    {
        using var database = new TestDatabase();
        var user = new ApiUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = "09120000000",
            NormalizedUserName = "09120000000",
            PhoneNumber = "09120000000"
        };

        database.Context.Users.Add(user);
        database.Context.UserRoles.Add(new IdentityUserRole<string>
        {
            UserId = user.Id,
            RoleId = "1"
        });
        await database.Context.SaveChangesAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddIdentityCore<ApiUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<DatabaseContext>();
        services.AddSingleton(database.Context);

        using var provider = services.BuildServiceProvider();
        var userManager = provider.GetRequiredService<UserManager<ApiUser>>();
        var accountService = new AccountService(userManager, null!, database.Context);

        var response = await accountService.AddRoleToUser(new AddRoleToUserModel
        {
            UserName = user.UserName,
            Role = "NotARealRole"
        });

        Assert.Equal(400, response.Code);

        var persistedUser = await userManager.FindByNameAsync(user.UserName);
        Assert.NotNull(persistedUser);
        var roles = await userManager.GetRolesAsync(persistedUser);
        Assert.Contains("User", roles);
    }

    [Fact]
    public async Task AddRoleToUser_ValidRole_ReplacesExistingRole()
    {
        using var database = new TestDatabase();
        var user = new ApiUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = "09120000001",
            NormalizedUserName = "09120000001",
            PhoneNumber = "09120000001"
        };

        database.Context.Users.Add(user);
        database.Context.UserRoles.Add(new IdentityUserRole<string>
        {
            UserId = user.Id,
            RoleId = "1"
        });
        await database.Context.SaveChangesAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddIdentityCore<ApiUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<DatabaseContext>();
        services.AddSingleton(database.Context);

        using var provider = services.BuildServiceProvider();
        var userManager = provider.GetRequiredService<UserManager<ApiUser>>();
        var accountService = new AccountService(userManager, null!, database.Context);
        var originalSecurityStamp = await userManager.GetSecurityStampAsync(user);

        var response = await accountService.AddRoleToUser(new AddRoleToUserModel
        {
            UserName = user.UserName,
            Role = " admin "
        });

        Assert.Equal(200, response.Code);

        var persistedUser = await userManager.FindByNameAsync(user.UserName);
        Assert.NotNull(persistedUser);
        var roles = await userManager.GetRolesAsync(persistedUser);
        Assert.Contains("Admin", roles);
        Assert.DoesNotContain("User", roles);
        Assert.NotEqual(originalSecurityStamp, await userManager.GetSecurityStampAsync(persistedUser));
    }
    [Fact]
    public async Task AddRoleToUser_CannotRemoveLastAdministrator()
    {
        using var database = new TestDatabase();
        var admin = new ApiUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = "09120000002",
            NormalizedUserName = "09120000002",
            PhoneNumber = "09120000002"
        };

        database.Context.Users.Add(admin);
        database.Context.UserRoles.Add(new IdentityUserRole<string>
        {
            UserId = admin.Id,
            RoleId = "2"
        });
        await database.Context.SaveChangesAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddIdentityCore<ApiUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<DatabaseContext>();
        services.AddSingleton(database.Context);

        using var provider = services.BuildServiceProvider();
        var userManager = provider.GetRequiredService<UserManager<ApiUser>>();
        var accountService = new AccountService(userManager, null!, database.Context);

        var response = await accountService.AddRoleToUser(new AddRoleToUserModel
        {
            UserName = admin.UserName,
            Role = "User"
        });

        Assert.Equal(409, response.Code);

        var persistedAdmin = await userManager.FindByNameAsync(admin.UserName);
        Assert.NotNull(persistedAdmin);
        var roles = await userManager.GetRolesAsync(persistedAdmin);
        Assert.Contains("Admin", roles);
        Assert.DoesNotContain("User", roles);
    }

}
