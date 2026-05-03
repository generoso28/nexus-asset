namespace NexusAsset.Api.Models;

public class Tenant
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Cnpj { get; set; } = string.Empty;
    public string Plano { get; set; } = "Inicial";
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;

    // Relacionamentos
    public ICollection<Asset> Assets { get; set; } = new List<Asset>();
}
