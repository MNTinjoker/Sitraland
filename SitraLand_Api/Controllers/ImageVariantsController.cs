using Microsoft.AspNetCore.Mvc;
using SitraLand_Api.Services.Interfaces;

namespace SitraLand_Api.Controllers;

[ApiController]
[Route("api/imageVariants")]
public sealed class ImageVariantsController : ControllerBase
{
    private readonly IImageVariantService _imageVariants;

    public ImageVariantsController(IImageVariantService imageVariants)
    {
        _imageVariants = imageVariants;
    }

    [HttpGet("{folder}/{fileName}")]
    [Produces("image/webp", "image/jpeg", "image/png")]
    public async Task<IActionResult> Get(
        string folder,
        string fileName,
        [FromQuery] int width = 640,
        CancellationToken cancellationToken = default)
    {
        var image = await _imageVariants.GetVariantAsync(folder, fileName, width, cancellationToken);
        if (image is null || !System.IO.File.Exists(image.PhysicalPath))
            return NotFound();

        Response.Headers.CacheControl = "public, max-age=604800";
        Response.Headers.Vary = "Accept";
        return PhysicalFile(image.PhysicalPath, image.ContentType, enableRangeProcessing: true);
    }
}
