using System.ComponentModel.DataAnnotations;

namespace Exo.WebApi.DTOs
{
    /// <summary>
    /// Credenciais enviadas para autenticação na API (POST /api/login).
    /// </summary>
    public class LoginRequisicaoDto
    {
        [Required(ErrorMessage = "O e-mail é obrigatório.")]
        [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "A senha é obrigatória.")]
        public string Senha { get; set; } = string.Empty;
    }

    /// <summary>
    /// Resposta retornada após login bem-sucedido contendo o token JWT.
    /// </summary>
    public class LoginRespostaDto
    {
        public string Token { get; set; } = string.Empty;
        public DateTime Expiracao { get; set; }
        public UsuarioRespostaDto Usuario { get; set; } = new();
    }
}

