using Exo.WebApi.Contexts;
using Exo.WebApi.Models;
using Microsoft.EntityFrameworkCore;

namespace Exo.WebApi.Repositories
{
    /// <summary>
    /// Implementação do repositório de Usuários utilizando Entity Framework Core.
    /// </summary>
    public class UsuarioRepository : IUsuarioRepository
    {
        private readonly ExoContext _context;

        public UsuarioRepository(ExoContext context)
        {
            _context = context;
        }

        public List<Usuario> Listar()
        {
            return _context.Usuarios.AsNoTracking().OrderBy(u => u.Id).ToList();
        }

        public Usuario? BuscarPorId(int id)
        {
            return _context.Usuarios.FirstOrDefault(u => u.Id == id);
        }

        public Usuario? BuscarPorEmail(string email)
        {
            string emailNormalizado = email.Trim().ToLower();
            return _context.Usuarios.FirstOrDefault(u => u.Email.ToLower() == emailNormalizado);
        }

        public Usuario Cadastrar(Usuario usuario)
        {
            _context.Usuarios.Add(usuario);
            _context.SaveChanges();
            return usuario;
        }

        public Usuario Atualizar(Usuario usuario)
        {
            _context.Usuarios.Update(usuario);
            _context.SaveChanges();
            return usuario;
        }

        public void Deletar(Usuario usuario)
        {
            _context.Usuarios.Remove(usuario);
            _context.SaveChanges();
        }
    }
}

