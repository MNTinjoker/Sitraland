using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SitraLand_Api.Services.Implementations;

namespace SitraLand_Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public sealed class ImageMigrationController : ControllerBase
{
    private readonly ImageMigrationService _migrationService;

    public ImageMigrationController(ImageMigrationService migrationService)
    {
        _migrationService = migrationService;
    }

    [HttpGet("inventory")]
    public async Task<IActionResult> Inventory(CancellationToken cancellationToken)
    {
        var result = await _migrationService.GetInventoryAsync(cancellationToken);
        return Ok(result);
    }

    [HttpPost("processBatch")]
    [RequestSizeLimit(64 * 1024)]
    public async Task<IActionResult> ProcessBatch([FromBody] ImageMigrationBatchRequest request, CancellationToken cancellationToken)
    {
        if (request?.Paths == null || request.Paths.Count is < 1 or > 10)
            return BadRequest(new { message = "هر درخواست باید شامل ۱ تا ۱۰ مسیر تصویر باشد." });

        var result = await _migrationService.ProcessBatchAsync(request.Paths, cancellationToken);
        return Ok(new { results = result });
    }
}

public sealed class ImageMigrationBatchRequest
{
    public List<string> Paths { get; set; } = new();
}
