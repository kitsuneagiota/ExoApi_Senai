using System.ComponentModel.DataAnnotations;

namespace Exo.WebApi.DTOs
{
    /// <summary>
    /// Dados públicos de um usuário (nunca expõe o hash da senha).
    /// </summary>
    public class UsuarioRespostaDto
    {
        public int Id { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;
    }

    /// <summary>
    /// Dados para cadastro de usuário (POST).
    /// </summary>
    public class UsuarioCriarDto
    {
        [Required(ErrorMessage = "O campo Nome é obrigatório.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Nome deve ter entre 2 e 100 caracteres.")]
        public string Nome { get; set; } = string.Empty;

        [Required(ErrorMessage = "O campo Email é obrigatório.")]
        [EmailAddress(ErrorMessage = "O formato do e-mail é inválido.")]
        [StringLength(255)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "O campo Senha é obrigatório.")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "A senha deve ter entre 6 e 100 caracteres.")]
        public string Senha { get; set; } = string.Empty;

        /// <summary>
        /// Perfil ("Admin" ou "Comum"). Apenas administradores autenticados podem criar outro "Admin".
        /// </summary>
        public string? Tipo { get; set; }
    }

    /// <summary>
    /// Dados para atualização completa de usuário (PUT).
    /// </summary>
    public class UsuarioAtualizarDto
    {
        [Required(ErrorMessage = "O campo Nome é obrigatório.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Nome deve ter entre 2 e 100 caracteres.")]
        public string Nome { get; set; } = string.Empty;

        [Required(ErrorMessage = "O campo Email é obrigatório.")]
        [EmailAddress(ErrorMessage = "O formato do e-mail é inválido.")]
        [StringLength(255)]
        public string Email { get; set; } = string.Empty;

        [StringLength(100, MinimumLength = 6, ErrorMessage = "A senha deve ter entre 6 e 100 caracteres.")]
        public string? Senha { get; set; }

        public string? Tipo { get; set; }
    }

    /// <summary>
    /// Dados para atualização parcial de usuário (PATCH).
    /// </summary>
    public class UsuarioAtualizarParcialDto
    {
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Nome deve ter entre 2 e 100 caracteres.")]
        public string? Nome { get; set; }

        [EmailAddress(ErrorMessage = "O formato do e-mail é inválido.")]
        [StringLength(255)]
        public string? Email { get; set; }

        [StringLength(100, MinimumLength = 6, ErrorMessage = "A senha deve ter entre 6 e 100 caracteres.")]
        public string? Senha { get; set; }

        public string? Tipo { get; set; }
    }
}

