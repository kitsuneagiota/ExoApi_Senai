namespace Exo.WebApi.Exceptions
{
    /// <summary>
    /// Exceção lançada quando um recurso solicitado não é encontrado no banco de dados (HTTP 404).
    /// </summary>
    public class RecursoNaoEncontradoException : Exception
    {
        public RecursoNaoEncontradoException(string mensagem) : base(mensagem) { }
    }

    /// <summary>
    /// Exceção lançada quando uma regra de negócio ou validação semântica é violada (HTTP 400).
    /// </summary>
    public class RegraNegocioException : Exception
    {
        public RegraNegocioException(string mensagem) : base(mensagem) { }
    }

    /// <summary>
    /// Exceção lançada quando há tentativa de criar ou alterar registro em conflito de unicidade (HTTP 409).
    /// </summary>
    public class ConflitoException : Exception
    {
        public ConflitoException(string mensagem) : base(mensagem) { }
    }

    /// <summary>
    /// Exceção lançada quando o usuário autenticado não tem permissão para a operação (HTTP 403).
    /// </summary>
    public class AcessoNegadoException : Exception
    {
        public AcessoNegadoException(string mensagem) : base(mensagem) { }
    }
}

