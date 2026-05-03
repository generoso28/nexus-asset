using Microsoft.EntityFrameworkCore;
using NexusAsset.Api.Models;

namespace NexusAsset.Api.Data;

public class NexusDbContext : DbContext
{
    public NexusDbContext(DbContextOptions<NexusDbContext> options) : base(options)
    {
    }

    public DbSet<Tenant> Tenants { get; set; }
    public DbSet<Asset> Assets { get; set; }
    public DbSet<Document> Documents { get; set; }
    public DbSet<MaintenanceEvent> MaintenanceEvents { get; set; }
    public DbSet<DocumentChunk> DocumentChunks { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        modelBuilder.HasPostgresExtension("vector");

        // Mapeamento Fluente
        modelBuilder.Entity<Asset>()
            .Property(a => a.ValorAquisicao)
            .HasColumnType("numeric"); // numeric é ideal no postgresql

        modelBuilder.Entity<MaintenanceEvent>()
            .Property(m => m.CustoPecas)
            .HasColumnType("numeric");

        modelBuilder.Entity<MaintenanceEvent>()
            .Property(m => m.CustoMaoObra)
            .HasColumnType("numeric");
    }
}
