namespace NexusAsset.Api.Models;

public class Document
{
    public Guid Id { get; set; }
    public Guid AssetId { get; set; }
    public Asset? Asset { get; set; }

    public string Titulo { get; set; } = string.Empty;
    public string Tipo { get; set; } = "Manual"; // Manual, Nota Fiscal, Esquema Elétrico
    public string UrlArmazenamento { get; set; } = string.Empty;
    public bool IndexadoRag { get; set; } = false;

    // Relacionamentos
    public ICollection<DocumentChunk> Chunks { get; set; } = new List<DocumentChunk>();
}
