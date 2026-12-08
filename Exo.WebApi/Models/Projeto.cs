using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Exo.WebApi.Models
{
    /// <summary>
    /// Entidade que representa um projeto gerenciado pela ExoApi.
    /// </summary>
    [Table("Projetos")]
    public class Projeto
    {
        /// <summary>
        /// Identificador único do projeto.
        /// </summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        /// <summary>
        /// Nome ou título do projeto.
        /// </summary>
        [Required(ErrorMessage = "O nome do projeto é obrigatório.")]
        [StringLength(150, MinimumLength = 3, ErrorMessage = "O nome do projeto deve ter entre 3 e 150 caracteres.")]
        public string NomeDoProjeto { get; set; } = string.Empty;

        /// <summary>
        /// Área de atuação ou departamento do projeto (ex.: Tecnologia, Educação).
        /// </summary>
        [Required(ErrorMessage = "A área do projeto é obrigatória.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "A área deve ter entre 2 e 100 caracteres.")]
        public string Area { get; set; } = string.Empty;

        /// <summary>
        /// Indica se o projeto está ativo/concluído (true) ou inativo/em aberto (false).
        /// </summary>
        public bool Status { get; set; }

        /// <summary>
        /// Descrição detalhada opcional sobre o escopo do projeto.
        /// </summary>
        [StringLength(500, ErrorMessage = "A descrição deve ter no máximo 500 caracteres.")]
        public string? Descricao { get; set; }

        /// <summary>
        /// Data de início prevista ou efetiva do projeto.
        /// </summary>
        public DateTime DataInicio { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Data de criação do registro no sistema.
        /// </summary>
        public DateTime DataCriacao { get; set; } = DateTime.UtcNow;
    }
}

