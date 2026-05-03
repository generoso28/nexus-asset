using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexusAsset.Api.Data;
using NexusAsset.Api.Models;

namespace NexusAsset.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DocumentsController : ControllerBase
{
    private readonly NexusDbContext _context;
    private readonly IWebHostEnvironment _env;

    public DocumentsController(NexusDbContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

    [HttpGet("asset/{assetId}")]
    public async Task<IActionResult> GetDocumentsByAsset(Guid assetId)
    {
        var docs = await _context.Documents
            .Where(d => d.AssetId == assetId)
            .ToListAsync();
        return Ok(docs);
    }

    [HttpPost("upload")]
    public async Task<IActionResult> UploadDocument([FromForm] Guid assetId, [FromForm] string titulo, IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest("Arquivo inválido");

        var uploadsFolder = Path.Combine(_env.ContentRootPath, "wwwroot", "uploads");
        if (!Directory.Exists(uploadsFolder))
            Directory.CreateDirectory(uploadsFolder);

        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
        var filePath = Path.Combine(uploadsFolder, fileName);

        using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        var doc = new Document
        {
            Id = Guid.NewGuid(),
            AssetId = assetId,
            Titulo = titulo,
            Tipo = Path.GetExtension(file.FileName).ToUpper().Replace(".", ""),
            UrlArmazenamento = $"/uploads/{fileName}",
            IndexadoRag = false
        };

        _context.Documents.Add(doc);
        await _context.SaveChangesAsync();

        // Trigger RAG indexing in the background or await it directly
        var ragService = HttpContext.RequestServices.GetRequiredService<NexusAsset.Api.Services.RagService>();
        await ragService.IndexDocumentAsync(doc.Id);

        return Ok(doc);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var doc = await _context.Documents.FindAsync(id);
        if (doc == null) return NotFound();

        // Split by lines, periods, hyphens or colons for industrial specs
        var chunks = _context.DocumentChunks.Where(c => c.DocumentId == id);
        _context.DocumentChunks.RemoveRange(chunks);

        _context.Documents.Remove(doc);
        await _context.SaveChangesAsync();
        return Ok();
    }
}
