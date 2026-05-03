using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexusAsset.Api.Services;

namespace NexusAsset.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RagController : ControllerBase
{
    private readonly RagService _ragService;

    public RagController(RagService ragService)
    {
        _ragService = ragService;
    }

    [HttpPost("index/{documentId}")]
    public async Task<IActionResult> IndexDocument(Guid documentId)
    {
        try
        {
            await _ragService.IndexDocumentAsync(documentId);
            return Ok(new { message = "Documento indexado com sucesso para RAG." });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Erro ao indexar documento.", detail = ex.Message });
        }
    }

    [HttpGet("chunks/{documentId}")]
    public async Task<IActionResult> GetChunks(Guid documentId, [FromServices] NexusAsset.Api.Data.NexusDbContext context)
    {
        var chunks = await context.DocumentChunks
            .Where(c => c.DocumentId == documentId)
            .Select(c => new { c.Content, c.PageNumber })
            .ToListAsync();
        return Ok(chunks);
    }

    [HttpPost("ask")]
    public async Task<IActionResult> AskQuestion([FromBody] RagQueryRequest request)
    {
        try
        {
            var answer = await _ragService.AskQuestionAsync(request.AssetId, request.Question);
            return Ok(new { answer });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Erro ao processar pergunta.", detail = ex.Message });
        }
    }
}

public class RagQueryRequest
{
    public Guid AssetId { get; set; }
    public string Question { get; set; } = string.Empty;
}
