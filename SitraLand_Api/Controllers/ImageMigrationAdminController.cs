using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SitraLand_Api.Services.Implementations;

namespace SitraLand_Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public sealed class ImageMigrationAdminController : ControllerBase
{
    private readonly ImageMigrationCoordinator _coordinator;

    public ImageMigrationAdminController(ImageMigrationCoordinator coordinator)
    {
        _coordinator = coordinator;
    }

    [HttpGet("inventory")]
    public async Task<IActionResult> Inventory(CancellationToken cancellationToken)
    {
        var result = await _coordinator.GetInventoryAsync(cancellationToken);
        return Ok(result);
    }

    [HttpPost("processResponsiveVariants")]
    [RequestSizeLimit(25 * 1024 * 1024)]
    public async Task<IActionResult> ProcessResponsiveVariants(
        [FromBody] ResponsiveVariantsAdminRequest request, CancellationToken cancellationToken)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.SourcePath) || request.Variants == null)
            return BadRequest(new { message = "مسیر تصویر و نسخه‌های واکنش‌گرا الزامی است." });

        try
        {
            var saved = await _coordinator.SaveResponsiveVariantsAsync(
                request.SourcePath, request.Variants, cancellationToken);
            return Ok(new { saved, sourcePath = request.SourcePath });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("processImage")]
    [RequestSizeLimit(15 * 1024 * 1024)]
    public async Task<IActionResult> ProcessImage(
        [FromBody] ImageMigrationAdminRequest request, CancellationToken cancellationToken)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.SourcePath) ||
            string.IsNullOrWhiteSpace(request.ImageBase64))
            return BadRequest(new { message = "مسیر تصویر و داده WebP الزامی است." });

        try
        {
            var result = await _coordinator.SaveWebpAsync(request.SourcePath, request.ImageBase64, cancellationToken);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}

public sealed class ImageMigrationAdminRequest
{
    public string SourcePath { get; set; } = string.Empty;
    public string ImageBase64 { get; set; } = string.Empty;
}

public sealed class ResponsiveVariantsAdminRequest
{
    public string SourcePath { get; set; } = string.Empty;
    public List<ResponsiveImageVariantPayload> Variants { get; set; } = new();
}
