using Microsoft.AspNetCore.Authorization;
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
            nameof(ProductsController.SaveProduct),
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
