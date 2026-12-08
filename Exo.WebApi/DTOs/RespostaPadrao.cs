namespace Exo.WebApi.DTOs
{
    /// <summary>
    /// Envelope padronizado para respostas de sucesso e erro em JSON ou XML.
    /// </summary>
    /// <typeparam name="T">Tipo dos dados retornados.</typeparam>
    public class RespostaPadrao<T>
    {
        public bool Sucesso { get; set; }
        public int StatusCode { get; set; }
        public string Mensagem { get; set; } = string.Empty;
        public T? Dados { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;

        public RespostaPadrao() { }

        public static RespostaPadrao<T> Ok(string mensagem, T dados, int statusCode = 200) =>
            new()
            {
                Sucesso = true,
                StatusCode = statusCode,
                Mensagem = mensagem,
                Dados = dados,
                Timestamp = DateTime.UtcNow
            };
    }

    /// <summary>
    /// Resposta padronizada para situações de erro (4xx e 5xx), compatível com JSON e XML.
    /// </summary>
    public class RespostaErro
    {
        public bool Sucesso { get; set; } = false;
        public int StatusCode { get; set; }
        public string Mensagem { get; set; } = string.Empty;
        public List<string> Erros { get; set; } = new();
        public string? Detalhes { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}

