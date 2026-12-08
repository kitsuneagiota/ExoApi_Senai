using Exo.WebApi.Models;

namespace Exo.WebApi.Repositories
{
    /// <summary>
    /// Contrato da camada de repositório para operações de persistência de Usuários.
    /// </summary>
    public interface IUsuarioRepository
    {
        List<Usuario> Listar();
        Usuario? BuscarPorId(int id);
        Usuario? BuscarPorEmail(string email);
        Usuario Cadastrar(Usuario usuario);
        Usuario Atualizar(Usuario usuario);
        void Deletar(Usuario usuario);
    }
}

