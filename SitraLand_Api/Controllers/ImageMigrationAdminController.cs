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

    [HttpPost("processBatch")]
    [RequestSizeLimit(64 * 1024)]
    public async Task<IActionResult> ProcessBatch([FromBody] ImageMigrationAdminBatchRequest request, CancellationToken cancellationToken)
    {
        if (request?.Paths == null || request.Paths.Count is < 1 or > 10)
            return BadRequest(new { message = "هر درخواست باید شامل ۱ تا ۱۰ مسیر تصویر باشد." });

        var result = await _coordinator.ProcessBatchAsync(request.Paths, cancellationToken);
        return Ok(new { results = result });
    }
}

public sealed class ImageMigrationAdminBatchRequest
{
    public List<string> Paths { get; set; } = new();
}
