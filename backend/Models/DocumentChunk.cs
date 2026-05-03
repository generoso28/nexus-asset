using System.ComponentModel.DataAnnotations.Schema;
using Pgvector;

namespace NexusAsset.Api.Models;

public class DocumentChunk
{
    public Guid Id { get; set; }
    public Guid DocumentId { get; set; }
    public Document? Document { get; set; }
    
    public string Content { get; set; } = string.Empty;
    
    public int PageNumber { get; set; }
    
    [Column(TypeName = "vector(384)")]
    public Vector? Embedding { get; set; }
}
