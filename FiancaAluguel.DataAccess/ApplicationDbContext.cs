using FiancaAluguel.Models.Models.Auth;
using FiancaAluguel.Models.Models.Scoring;
using Microsoft.EntityFrameworkCore;
using FiancaAluguel.Models.Models.Clicksign;

namespace FiancaAluguel.DataAccess;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    // DbSets
    public DbSet<RealStateAgency> RealStateAgencies { get; set; }
    public DbSet<Employee> Employees { get; set; }
    public DbSet<RealStateAgencyInformation> RealStateAgencyInformations { get; set; }
    public DbSet<RealStateAgencyAddress> RealStateAgencyAddresses { get; set; }
    public DbSet<EmployeeContact> EmployeeContacts { get; set; }
    public DbSet<Client> Clients { get; set; }

    // DbSets para Scoring
    public DbSet<AnaliseScore> AnalisesScore { get; set; }
    public DbSet<Requisitante> Requisitantes { get; set; }
    public DbSet<PlanoFianca> PlanosFianca { get; set; }
    public DbSet<DadosComplementaresImovel> DadosComplementares { get; set; }

    // Clicksign
    public DbSet<Envelope> Envelopes { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure your entities here
        // Example: modelBuilder.ApplyConfiguration(new YourEntityConfiguration());

        // Configurações para entidades de Scoring
        modelBuilder.Entity<AnaliseScore>()
            .HasMany(a => a.Requisitantes)
            .WithOne(r => r.AnaliseScore)
            .HasForeignKey(r => r.AnaliseScoreId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<AnaliseScore>()
            .HasOne(a => a.PlanoSelecionado)
            .WithMany()
            .HasForeignKey(a => a.PlanoSelecionadoId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<AnaliseScore>()
            .HasOne(a => a.DadosComplementares)
            .WithOne(d => d.AnaliseScore)
            .HasForeignKey<DadosComplementaresImovel>(d => d.AnaliseScoreId)
            .OnDelete(DeleteBehavior.Cascade);

        // Configurações de enum para string
        modelBuilder.Entity<AnaliseScore>()
            .Property(a => a.TipoAnalise)
            .HasConversion<string>();

        modelBuilder.Entity<AnaliseScore>()
            .Property(a => a.Status)
            .HasConversion<string>();

        modelBuilder.Entity<Requisitante>()
            .Property(r => r.Tipo)
            .HasConversion<string>();

        modelBuilder.Entity<PlanoFianca>()
            .Property(p => p.Tipo)
            .HasConversion<string>();

        modelBuilder.Entity<DadosComplementaresImovel>()
            .Property(d => d.TipoImovel)
            .HasConversion<string>();
    }
}
