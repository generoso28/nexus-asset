using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexusAsset.Api.Data;
using NexusAsset.Api.Models;

namespace NexusAsset.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AssetsController : ControllerBase
{
    private readonly NexusDbContext _context;

    public AssetsController(NexusDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAssets()
    {
        // Retorna a lista de ativos e carrega o Tenant correspondente
        var assets = await _context.Assets.Include(a => a.Tenant).ToListAsync();
        return Ok(assets);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetAsset(Guid id)
    {
        var asset = await _context.Assets
            .Include(a => a.Tenant)
            .Include(a => a.Documents)
            .Include(a => a.MaintenanceEvents)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (asset == null) return NotFound();

        return Ok(asset);
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsset(Asset asset)
    {
        asset.Id = Guid.NewGuid();
        
        // Gera um QRCode simbólico (Hash rápido) para acesso da página do ativo
        asset.CodigoQr = $"NX-{asset.Id.ToString().Substring(0, 8).ToUpper()}";

        _context.Assets.Add(asset);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetAsset), new { id = asset.Id }, asset);
    }
}
