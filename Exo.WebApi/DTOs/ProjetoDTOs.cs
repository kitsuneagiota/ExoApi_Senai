using System.ComponentModel.DataAnnotations;

namespace Exo.WebApi.DTOs
{
    /// <summary>
    /// Dados de retorno de um projeto.
    /// </summary>
    public class ProjetoRespostaDto
    {
        public int Id { get; set; }
        public string NomeDoProjeto { get; set; } = string.Empty;
        public string Area { get; set; } = string.Empty;
        public bool Status { get; set; }
        public string? Descricao { get; set; }
        public DateTime DataInicio { get; set; }
        public DateTime DataCriacao { get; set; }
    }

    /// <summary>
    /// Dados para cadastro de um novo projeto (POST).
    /// </summary>
    public class ProjetoCriarDto
    {
        [Required(ErrorMessage = "O campo NomeDoProjeto é obrigatório.")]
        [StringLength(150, MinimumLength = 3, ErrorMessage = "NomeDoProjeto deve ter entre 3 e 150 caracteres.")]
        public string NomeDoProjeto { get; set; } = string.Empty;

        [Required(ErrorMessage = "O campo Area é obrigatório.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Area deve ter entre 2 e 100 caracteres.")]
        public string Area { get; set; } = string.Empty;

        public bool Status { get; set; }

        [StringLength(500, ErrorMessage = "Descricao deve ter no máximo 500 caracteres.")]
        public string? Descricao { get; set; }

        public DateTime? DataInicio { get; set; }
    }

    /// <summary>
    /// Dados para atualização completa de um projeto existente (PUT).
    /// </summary>
    public class ProjetoAtualizarDto
    {
        [Required(ErrorMessage = "O campo NomeDoProjeto é obrigatório.")]
        [StringLength(150, MinimumLength = 3, ErrorMessage = "NomeDoProjeto deve ter entre 3 e 150 caracteres.")]
        public string NomeDoProjeto { get; set; } = string.Empty;

        [Required(ErrorMessage = "O campo Area é obrigatório.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Area deve ter entre 2 e 100 caracteres.")]
        public string Area { get; set; } = string.Empty;

        [Required(ErrorMessage = "O campo Status é obrigatório.")]
        public bool Status { get; set; }

        [StringLength(500, ErrorMessage = "Descricao deve ter no máximo 500 caracteres.")]
        public string? Descricao { get; set; }

        public DateTime? DataInicio { get; set; }
    }

    /// <summary>
    /// Dados para atualização parcial de um projeto existente (PATCH).
    /// Apenas os campos informados (não nulos) serão alterados.
    /// </summary>
    public class ProjetoAtualizarParcialDto
    {
        [StringLength(150, MinimumLength = 3, ErrorMessage = "NomeDoProjeto deve ter entre 3 e 150 caracteres.")]
        public string? NomeDoProjeto { get; set; }

        [StringLength(100, MinimumLength = 2, ErrorMessage = "Area deve ter entre 2 e 100 caracteres.")]
        public string? Area { get; set; }

        public bool? Status { get; set; }

        [StringLength(500, ErrorMessage = "Descricao deve ter no máximo 500 caracteres.")]
        public string? Descricao { get; set; }

        public DateTime? DataInicio { get; set; }
    }
}

