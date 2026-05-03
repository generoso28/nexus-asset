namespace NexusAsset.Api.Models;

public class Asset
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Tenant? Tenant { get; set; }

    public string Nome { get; set; } = string.Empty;
    public string Modelo { get; set; } = string.Empty;
    public string NumeroSerie { get; set; } = string.Empty;
    public string CodigoQr { get; set; } = string.Empty;
    
    public DateTime DataCompra { get; set; }
    public decimal ValorAquisicao { get; set; }
    public string Status { get; set; } = "OK"; // OK, ATENCAO, CRITICO

    // Relacionamentos
    public ICollection<Document> Documents { get; set; } = new List<Document>();
    public ICollection<MaintenanceEvent> MaintenanceEvents { get; set; } = new List<MaintenanceEvent>();
}
