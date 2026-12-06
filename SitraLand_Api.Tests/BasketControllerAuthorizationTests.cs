using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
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

    [Fact]
    public void CustomerOrderEndpoints_RequireUserRole()
    {
        foreach (var methodName in new[] { nameof(BasketController.GetMyOrders), nameof(BasketController.GetMyOrder) })
        {
            var attribute = typeof(BasketController).GetMethod(methodName)!
                .GetCustomAttributes(typeof(AuthorizeAttribute), false)
                .Cast<AuthorizeAttribute>()
                .SingleOrDefault();
            Assert.NotNull(attribute);
            Assert.Equal("User", attribute!.Roles);
        }
    }

    [Fact]
    public void SaveBasket_HasRateLimitAndRequestSizeLimit()
    {
        var method = typeof(BasketController).GetMethod(nameof(BasketController.SaveBasket))!;

        var rateLimit = method.GetCustomAttributes(typeof(EnableRateLimitingAttribute), false)
            .Cast<EnableRateLimitingAttribute>()
            .SingleOrDefault();
        var requestSize = method.GetCustomAttributes(typeof(RequestSizeLimitAttribute), false)
            .Cast<RequestSizeLimitAttribute>()
            .SingleOrDefault();

        Assert.NotNull(rateLimit);
        Assert.Equal("basket-save", rateLimit!.PolicyName);
        Assert.NotNull(requestSize);
    }
}
