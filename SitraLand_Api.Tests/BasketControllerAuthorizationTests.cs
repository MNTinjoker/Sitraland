using Microsoft.AspNetCore.Authorization;
using SitraLand_Api.Controllers;

namespace SitraLand_Api.Tests;

public class BasketControllerAuthorizationTests
{
    [Fact]
    public void GetBasket_RequiresAdminRole()
    {
        var attribute = typeof(BasketController)
            .GetMethod(nameof(BasketController.GetBasket))!
            .GetCustomAttributes(typeof(AuthorizeAttribute), false)
            .Cast<AuthorizeAttribute>()
            .SingleOrDefault();

        Assert.NotNull(attribute);
        Assert.Equal("Admin", attribute!.Roles);
    }
}