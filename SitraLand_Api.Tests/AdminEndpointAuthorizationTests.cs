using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using SitraLand_Api.Controllers;

namespace SitraLand_Api.Tests;

public class AdminEndpointAuthorizationTests
{
    [Fact]
    public void AccountAdminEndpoints_RequireAdminRole()
    {
        AssertAdminOnly(typeof(AccountController),
            nameof(AccountController.AddRoleToUser),
            nameof(AccountController.AdminResetPassword),
            nameof(AccountController.GetRoleBasedUsers),
            nameof(AccountController.GetRoles));
    }

    [Fact]
    public void ProductAdminEndpoints_RequireAdminRole()
    {
        AssertAdminOnly(typeof(ProductsController),
            nameof(ProductsController.GetProducts),
            nameof(ProductsController.GetProductForAdmin),
            nameof(ProductsController.SaveProduct),
            nameof(ProductsController.DeactivateProduct),
            nameof(ProductsController.ActivateProduct),
            nameof(ProductsController.DeleteProductPost),
            nameof(ProductsController.DeleteProduct),
            nameof(ProductsController.SaveCategory),
            nameof(ProductsController.DeleteCategory),
            nameof(ProductsController.SaveProductGallery),
            nameof(ProductsController.DeleteProductGalleryImage),
            nameof(ProductsController.SetMainGalleryImage));
    }

    [Fact]
    public void BasketAdminEndpoints_RequireAdminRole()
    {
        AssertAdminOnly(typeof(BasketController),
            nameof(BasketController.GetAllBasket),
            nameof(BasketController.GetBasket),
            nameof(BasketController.UpdateBasket),
            nameof(BasketController.CancelBasket),
            nameof(BasketController.DeleteBasket),
            nameof(BasketController.SendOrderConfirm));
    }

    [Fact]
    public void SiteSettingsWriteEndpoint_RequiresAdminRole()
    {
        AssertAdminOnly(typeof(SiteSettingsController),
            nameof(SiteSettingsController.SaveSetting));
    }

    [Fact]
    public void ProductUploadEndpoints_RequireAdminAndHaveRequestSizeLimits()
    {
        var uploadMethods = new[]
        {
            nameof(ProductsController.SaveProduct),
            nameof(ProductsController.SaveCategory),
            nameof(ProductsController.SaveProductGallery)
        };

        foreach (var methodName in uploadMethods)
        {
            var method = typeof(ProductsController).GetMethod(methodName);
            Assert.NotNull(method);

            var authorization = method!.GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
                .Cast<AuthorizeAttribute>();
            Assert.Contains(authorization, attribute => attribute.Roles == "Admin");

            var requestSizeLimit = method.GetCustomAttributes(typeof(RequestSizeLimitAttribute), inherit: true)
                .Cast<RequestSizeLimitAttribute>()
                .SingleOrDefault();
            Assert.NotNull(requestSizeLimit);
        }
    }

    [Fact]
    public void PublicAuthenticationEndpoints_HaveRateLimits()
    {
        var login = typeof(AccountController).GetMethod(nameof(AccountController.Login))!;
        var signup = typeof(AccountController).GetMethod(nameof(AccountController.SignUp))!;

        var loginRateLimit = login.GetCustomAttributes(typeof(EnableRateLimitingAttribute), inherit: true)
            .Cast<EnableRateLimitingAttribute>()
            .SingleOrDefault();
        var signupRateLimit = signup.GetCustomAttributes(typeof(EnableRateLimitingAttribute), inherit: true)
            .Cast<EnableRateLimitingAttribute>()
            .SingleOrDefault();

        Assert.NotNull(loginRateLimit);
        Assert.Equal("auth-login", loginRateLimit!.PolicyName);
        Assert.NotNull(signupRateLimit);
        Assert.Equal("auth-signup", signupRateLimit!.PolicyName);
    }

    private static void AssertAdminOnly(Type controllerType, params string[] methodNames)
    {
        foreach (var methodName in methodNames)
        {
            var method = controllerType.GetMethod(methodName);
            Assert.NotNull(method);

            var attributes = method!.GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
                .Cast<AuthorizeAttribute>()
                .ToArray();

            Assert.Contains(attributes, attribute => attribute.Roles == "Admin");
        }
    }
}
