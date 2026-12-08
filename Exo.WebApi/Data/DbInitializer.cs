using Exo.WebApi.Contexts;
using Exo.WebApi.Models;
using Microsoft.AspNetCore.Identity;

namespace Exo.WebApi.Data
{
    /// <summary>
    /// Garante a criação do banco de dados e popula dados iniciais seguros (usuários com senha em hash e projetos exemplo).
    /// </summary>
    public static class DbInitializer
    {
        public static void Inicializar(ExoContext context, IPasswordHasher<Usuario> passwordHasher)
        {
            context.Database.EnsureCreated();

            if (!context.Usuarios.Any())
            {
                var admin = new Usuario
                {
                    Nome = "Administrador ExoApi",
                    Email = "admin@exoapi.com",
                    Tipo = "Admin"
                };
                admin.SenhaHash = passwordHasher.HashPassword(admin, "Admin@123");

                var comum = new Usuario
                {
                    Nome = "Usuário Padrão",
                    Email = "usuario@exoapi.com",
                    Tipo = "Comum"
                };
                comum.SenhaHash = passwordHasher.HashPassword(comum, "User@123");

                context.Usuarios.AddRange(admin, comum);
                context.SaveChanges();
            }

            if (!context.Projetos.Any())
            {
                context.Projetos.AddRange(
                    new Projeto
                    {
                        NomeDoProjeto = "Sistema de Gestão Acadêmica",
                        Area = "Educação",
                        Status = true,
                        Descricao = "Plataforma integrada para acompanhamento de turmas e notas.",
                        DataInicio = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc),
                        DataCriacao = DateTime.UtcNow
                    },
                    new Projeto
                    {
                        NomeDoProjeto = "Portal de Automação Industrial",
                        Area = "Tecnologia",
                        Status = false,
                        Descricao = "Dashboard IoT para monitoramento de sensores em tempo real.",
                        DataInicio = new DateTime(2026, 4, 15, 0, 0, 0, DateTimeKind.Utc),
                        DataCriacao = DateTime.UtcNow
                    },
                    new Projeto
                    {
                        NomeDoProjeto = "App Controle de Estoque",
                        Area = "Logística",
                        Status = true,
                        Descricao = "Aplicativo mobile para conferência de entrada e saída de insumos.",
                        DataInicio = new DateTime(2026, 3, 10, 0, 0, 0, DateTimeKind.Utc),
                        DataCriacao = DateTime.UtcNow
                    }
                );
                context.SaveChanges();
            }
        }
    }
}

