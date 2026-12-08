using Exo.WebApi.Models;

namespace Exo.WebApi.Repositories
{
    /// <summary>
    /// Contrato da camada de repositório para operações de persistência de Projetos.
    /// </summary>
    public interface IProjetoRepository
    {
        List<Projeto> Listar(string? area = null, bool? status = null);
        Projeto? BuscarPorId(int id);
        Projeto? BuscarPorNome(string nome);
        Projeto Cadastrar(Projeto projeto);
        Projeto Atualizar(Projeto projeto);
        void Deletar(Projeto projeto);
    }
}

