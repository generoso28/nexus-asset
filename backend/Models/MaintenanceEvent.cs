namespace NexusAsset.Api.Models;

public class MaintenanceEvent
{
    public Guid Id { get; set; }
    public Guid AssetId { get; set; }
    public Asset? Asset { get; set; }

    public string Tipo { get; set; } = "Preventiva"; // Preventiva, Corretiva
    public DateTime DataEvento { get; set; }
    public string Descricao { get; set; } = string.Empty;
    
    public decimal CustoPecas { get; set; }
    public decimal CustoMaoObra { get; set; }
    public int DowntimeMinutos { get; set; }
}
