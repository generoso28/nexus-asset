using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexusAsset.Api.Data;
using NexusAsset.Api.Models;

namespace NexusAsset.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MaintenanceController : ControllerBase
{
    private readonly NexusDbContext _context;

    public MaintenanceController(NexusDbContext context)
    {
        _context = context;
    }

    [HttpGet("asset/{assetId}")]
    public async Task<IActionResult> GetMaintenanceByAsset(Guid assetId)
    {
        var logs = await _context.MaintenanceEvents
            .Where(m => m.AssetId == assetId)
            .OrderByDescending(m => m.DataEvento)
            .ToListAsync();
        return Ok(logs);
    }

    [HttpPost]
    public async Task<IActionResult> RegisterMaintenance(MaintenanceEvent maintenance)
    {
        maintenance.Id = Guid.NewGuid();
        if (maintenance.DataEvento == default)
            maintenance.DataEvento = DateTime.UtcNow;

        _context.MaintenanceEvents.Add(maintenance);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetMaintenanceByAsset), new { assetId = maintenance.AssetId }, maintenance);
    }
}
