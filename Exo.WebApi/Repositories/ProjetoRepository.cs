using Exo.WebApi.Contexts;
using Exo.WebApi.Models;
using Microsoft.EntityFrameworkCore;

namespace Exo.WebApi.Repositories
{
    /// <summary>
    /// Implementação do repositório de Projetos utilizando Entity Framework Core.
    /// </summary>
    public class ProjetoRepository : IProjetoRepository
    {
        private readonly ExoContext _context;

        public ProjetoRepository(ExoContext context)
        {
            _context = context;
        }

        public List<Projeto> Listar(string? area = null, bool? status = null)
        {
            IQueryable<Projeto> query = _context.Projetos.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(area))
            {
                string areaNormalizada = area.Trim().ToLower();
                query = query.Where(p => p.Area.ToLower().Contains(areaNormalizada));
            }

            if (status.HasValue)
            {
                query = query.Where(p => p.Status == status.Value);
            }

            return query.OrderBy(p => p.Id).ToList();
        }

        public Projeto? BuscarPorId(int id)
        {
            return _context.Projetos.FirstOrDefault(p => p.Id == id);
        }

        public Projeto? BuscarPorNome(string nome)
        {
            string nomeNormalizado = nome.Trim().ToLower();
            return _context.Projetos
                .AsNoTracking()
                .FirstOrDefault(p => p.NomeDoProjeto.ToLower() == nomeNormalizado);
        }

        public Projeto Cadastrar(Projeto projeto)
        {
            _context.Projetos.Add(projeto);
            _context.SaveChanges();
            return projeto;
        }

        public Projeto Atualizar(Projeto projeto)
        {
            _context.Projetos.Update(projeto);
            _context.SaveChanges();
            return projeto;
        }

        public void Deletar(Projeto projeto)
        {
            _context.Projetos.Remove(projeto);
            _context.SaveChanges();
        }
    }
}

