using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexusAsset.Api.Data;
using NexusAsset.Api.Models;

namespace NexusAsset.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TenantsController : ControllerBase
{
    private readonly NexusDbContext _context;

    public TenantsController(NexusDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetTenants()
    {
        var tenants = await _context.Tenants.ToListAsync();
        return Ok(tenants);
    }

    [HttpPost]
    public async Task<IActionResult> CreateTenant(Tenant tenant)
    {
        tenant.Id = Guid.NewGuid();
        if (tenant.CriadoEm == default)
        {
            tenant.CriadoEm = DateTime.UtcNow;
        }
        
        _context.Tenants.Add(tenant);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetTenants), new { id = tenant.Id }, tenant);
    }
}
