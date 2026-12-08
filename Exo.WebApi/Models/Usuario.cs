using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Exo.WebApi.Models
{
    /// <summary>
    /// Entidade que representa um usuário autenticado no sistema ExoApi.
    /// </summary>
    [Table("Usuarios")]
    public class Usuario
    {
        /// <summary>
        /// Identificador único do usuário.
        /// </summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        /// <summary>
        /// Nome completo do usuário.
        /// </summary>
        [Required(ErrorMessage = "O nome do usuário é obrigatório.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "O nome deve ter entre 2 e 100 caracteres.")]
        public string Nome { get; set; } = string.Empty;

        /// <summary>
        /// E-mail único utilizado para login.
        /// </summary>
        [Required(ErrorMessage = "O e-mail é obrigatório.")]
        [EmailAddress(ErrorMessage = "Formato de e-mail inválido.")]
        [StringLength(255)]
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Hash seguro da senha gerado via PBKDF2 (nunca armazenada em texto puro).
        /// </summary>
        [Required]
        public string SenhaHash { get; set; } = string.Empty;

        /// <summary>
        /// Perfil de autorização do usuário ("Admin" ou "Comum").
        /// </summary>
        [Required]
        [StringLength(30)]
        public string Tipo { get; set; } = "Comum";
    }
}

