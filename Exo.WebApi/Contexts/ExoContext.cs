using Exo.WebApi.Models;
using Microsoft.EntityFrameworkCore;

namespace Exo.WebApi.Contexts
{
    /// <summary>
    /// Contexto do Entity Framework Core responsável pelo mapeamento objeto-relacional da ExoApi.
    /// Suporta SQL Server (para produção/SSMS) e SQLite (para execução local imediata sem servidor externo).
    /// </summary>
    public class ExoContext : DbContext
    {
        public ExoContext() { }

        public ExoContext(DbContextOptions<ExoContext> options) : base(options) { }

        public DbSet<Projeto> Projetos { get; set; }
        public DbSet<Usuario> Usuarios { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseSqlServer(
                    "Server=localhost\\SQLEXPRESS;Database=ExoApi;Trusted_Connection=True;TrustServerCertificate=True;");
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Projeto>(entity =>
            {
                entity.HasKey(p => p.Id);
                entity.Property(p => p.NomeDoProjeto).IsRequired().HasMaxLength(150);
                entity.Property(p => p.Area).IsRequired().HasMaxLength(100);
                entity.Property(p => p.Descricao).HasMaxLength(500);
                entity.HasIndex(p => p.NomeDoProjeto).IsUnique();
            });

            modelBuilder.Entity<Usuario>(entity =>
            {
                entity.HasKey(u => u.Id);
                entity.Property(u => u.Nome).IsRequired().HasMaxLength(100);
                entity.Property(u => u.Email).IsRequired().HasMaxLength(255);
                entity.Property(u => u.SenhaHash).IsRequired();
                entity.Property(u => u.Tipo).IsRequired().HasMaxLength(30).HasDefaultValue("Comum");
                entity.HasIndex(u => u.Email).IsUnique();
            });
        }
    }
}

