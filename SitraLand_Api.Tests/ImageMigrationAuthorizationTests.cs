using Microsoft.AspNetCore.Authorization;
using SitraLand_Api.Controllers;

namespace SitraLand_Api.Tests;

public class ImageMigrationAuthorizationTests
{
    [Fact]
    public void MigrationController_RequiresAdminRoleAtControllerLevel()
    {
        var attributes = typeof(ImageMigrationAdminController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>();

        Assert.Contains(attributes, attribute => attribute.Roles == "Admin");
    }

    [Fact]
    public void MigrationBatchEndpoint_HasRequestSizeLimit()
    {
        var method = typeof(ImageMigrationAdminController).GetMethod(nameof(ImageMigrationAdminController.ProcessBatch));
        Assert.NotNull(method);
        Assert.NotNull(method!.GetCustomAttributes(typeof(Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute), inherit: true)
            .Cast<Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute>().SingleOrDefault());
    }
}
