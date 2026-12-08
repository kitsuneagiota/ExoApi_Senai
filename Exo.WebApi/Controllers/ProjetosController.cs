using Exo.WebApi.DTOs;
using Exo.WebApi.Exceptions;
using Exo.WebApi.Models;
using Exo.WebApi.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Exo.WebApi.Controllers
{
    /// <summary>
    /// Controlador responsável pelo gerenciamento completo de projetos (CRUD + PATCH).
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [Produces("application/json", "application/xml")]
    public class ProjetosController : ControllerBase
    {
        private readonly IProjetoRepository _projetoRepository;

        public ProjetosController(IProjetoRepository projetoRepository)
        {
            _projetoRepository = projetoRepository;
        }

        /// <summary>
        /// Lista todos os projetos cadastrados, com filtros opcionais por área e status.
        /// </summary>
        /// <param name="area">Filtro opcional pelo nome parcial ou completo da área.</param>
        /// <param name="status">Filtro opcional pelo status (true = ativo/concluído, false = inativo/em aberto).</param>
        /// <returns>Lista de projetos encontrados.</returns>
        /// <response code="200">Lista de projetos retornada com sucesso.</response>
        [HttpGet]
        [AllowAnonymous]
        [ProducesResponseType(typeof(RespostaPadrao<List<ProjetoRespostaDto>>), StatusCodes.Status200OK)]
        public IActionResult Listar([FromQuery] string? area = null, [FromQuery] bool? status = null)
        {
            var projetos = _projetoRepository.Listar(area, status)
                .Select(MapearParaDto)
                .ToList();

            return Ok(RespostaPadrao<List<ProjetoRespostaDto>>.Ok(
                $"{projetos.Count} projeto(s) encontrado(s).",
                projetos));
        }

        /// <summary>
        /// Busca um projeto específico pelo seu identificador único.
        /// </summary>
        /// <param name="id">ID do projeto.</param>
        /// <returns>Dados do projeto localizado.</returns>
        /// <response code="200">Projeto encontrado com sucesso.</response>
        /// <response code="400">ID inválido (deve ser maior que zero).</response>
        /// <response code="404">Projeto não encontrado para o ID informado.</response>
        [HttpGet("{id:int}")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(RespostaPadrao<ProjetoRespostaDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status404NotFound)]
        public IActionResult BuscarPorId(int id)
        {
            var projeto = ObterProjetoOuLancarErro(id);
            return Ok(RespostaPadrao<ProjetoRespostaDto>.Ok("Projeto encontrado com sucesso.", MapearParaDto(projeto)));
        }

        /// <summary>
        /// Cadastra um novo projeto no sistema. Requer usuário autenticado (Admin ou Comum).
        /// </summary>
        /// <param name="dados">Dados do novo projeto.</param>
        /// <returns>Projeto recém-cadastrado.</returns>
        /// <response code="201">Projeto cadastrado com sucesso.</response>
        /// <response code="400">Dados inválidos na requisição.</response>
        /// <response code="401">Token JWT ausente ou inválido.</response>
        /// <response code="409">Já existe um projeto cadastrado com este nome.</response>
        [HttpPost]
        [Authorize]
        [Consumes("application/json", "application/xml")]
        [ProducesResponseType(typeof(RespostaPadrao<ProjetoRespostaDto>), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status409Conflict)]
        public IActionResult Cadastrar([FromBody] ProjetoCriarDto dados)
        {
            var existente = _projetoRepository.BuscarPorNome(dados.NomeDoProjeto);
            if (existente != null)
            {
                throw new ConflitoException($"Já existe um projeto cadastrado com o nome '{dados.NomeDoProjeto.Trim()}'.");
            }

            var novoProjeto = new Projeto
            {
                NomeDoProjeto = dados.NomeDoProjeto.Trim(),
                Area = dados.Area.Trim(),
                Status = dados.Status,
                Descricao = dados.Descricao?.Trim(),
                DataInicio = dados.DataInicio ?? DateTime.UtcNow,
                DataCriacao = DateTime.UtcNow
            };

            var criado = _projetoRepository.Cadastrar(novoProjeto);
            var dto = MapearParaDto(criado);

            return CreatedAtAction(
                nameof(BuscarPorId),
                new { id = criado.Id },
                RespostaPadrao<ProjetoRespostaDto>.Ok("Projeto cadastrado com sucesso.", dto, StatusCodes.Status201Created));
        }

        /// <summary>
        /// Atualiza todos os dados de um projeto existente. Requer usuário autenticado (Admin ou Comum).
        /// </summary>
        /// <param name="id">ID do projeto a ser atualizado.</param>
        /// <param name="dados">Novos dados completos do projeto.</param>
        /// <returns>Projeto atualizado.</returns>
        /// <response code="200">Projeto atualizado com sucesso.</response>
        /// <response code="400">ID ou dados inválidos.</response>
        /// <response code="401">Token JWT ausente ou inválido.</response>
        /// <response code="404">Projeto não encontrado.</response>
        /// <response code="409">Outro projeto já utiliza o mesmo nome.</response>
        [HttpPut("{id:int}")]
        [Authorize]
        [Consumes("application/json", "application/xml")]
        [ProducesResponseType(typeof(RespostaPadrao<ProjetoRespostaDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status409Conflict)]
        public IActionResult Atualizar(int id, [FromBody] ProjetoAtualizarDto dados)
        {
            var projeto = ObterProjetoOuLancarErro(id);

            var duplicado = _projetoRepository.BuscarPorNome(dados.NomeDoProjeto);
            if (duplicado != null && duplicado.Id != id)
            {
                throw new ConflitoException($"Já existe outro projeto cadastrado com o nome '{dados.NomeDoProjeto.Trim()}'.");
            }

            projeto.NomeDoProjeto = dados.NomeDoProjeto.Trim();
            projeto.Area = dados.Area.Trim();
            projeto.Status = dados.Status;
            projeto.Descricao = dados.Descricao?.Trim();
            if (dados.DataInicio.HasValue)
            {
                projeto.DataInicio = dados.DataInicio.Value;
            }

            var atualizado = _projetoRepository.Atualizar(projeto);
            return Ok(RespostaPadrao<ProjetoRespostaDto>.Ok("Projeto atualizado com sucesso.", MapearParaDto(atualizado)));
        }

        /// <summary>
        /// Atualiza parcialmente um projeto existente (apenas os campos informados). Requer usuário autenticado.
        /// </summary>
        /// <param name="id">ID do projeto a ser atualizado.</param>
        /// <param name="dados">Campos opcionais para atualização parcial.</param>
        /// <returns>Projeto atualizado.</returns>
        /// <response code="200">Projeto atualizado parcialmente com sucesso.</response>
        /// <response code="400">Nenhum campo informado para atualização ou dados inválidos.</response>
        /// <response code="401">Token JWT ausente ou inválido.</response>
        /// <response code="404">Projeto não encontrado.</response>
        /// <response code="409">Outro projeto já utiliza o mesmo nome.</response>
        [HttpPatch("{id:int}")]
        [Authorize]
        [Consumes("application/json", "application/xml")]
        [ProducesResponseType(typeof(RespostaPadrao<ProjetoRespostaDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status409Conflict)]
        public IActionResult AtualizarParcial(int id, [FromBody] ProjetoAtualizarParcialDto dados)
        {
            if (dados.NomeDoProjeto == null &&
                dados.Area == null &&
                !dados.Status.HasValue &&
                dados.Descricao == null &&
                !dados.DataInicio.HasValue)
            {
                throw new RegraNegocioException("Informe pelo menos um campo válido para atualização parcial.");
            }

            var projeto = ObterProjetoOuLancarErro(id);

            if (dados.NomeDoProjeto != null)
            {
                var duplicado = _projetoRepository.BuscarPorNome(dados.NomeDoProjeto);
                if (duplicado != null && duplicado.Id != id)
                {
                    throw new ConflitoException($"Já existe outro projeto cadastrado com o nome '{dados.NomeDoProjeto.Trim()}'.");
                }
                projeto.NomeDoProjeto = dados.NomeDoProjeto.Trim();
            }

            if (dados.Area != null)
            {
                projeto.Area = dados.Area.Trim();
            }

            if (dados.Status.HasValue)
            {
                projeto.Status = dados.Status.Value;
            }

            if (dados.Descricao != null)
            {
                projeto.Descricao = dados.Descricao.Trim();
            }

            if (dados.DataInicio.HasValue)
            {
                projeto.DataInicio = dados.DataInicio.Value;
            }

            var atualizado = _projetoRepository.Atualizar(projeto);
            return Ok(RespostaPadrao<ProjetoRespostaDto>.Ok("Projeto atualizado parcialmente com sucesso.", MapearParaDto(atualizado)));
        }

        /// <summary>
        /// Exclui um projeto do banco de dados. Operação restrita a usuários autenticados com perfil Admin.
        /// </summary>
        /// <param name="id">ID do projeto a ser excluído.</param>
        /// <returns>Confirmação da exclusão.</returns>
        /// <response code="200">Projeto excluído com sucesso.</response>
        /// <response code="400">ID inválido.</response>
        /// <response code="401">Token JWT ausente ou inválido.</response>
        /// <response code="403">Usuário autenticado não possui permissão de Administrador.</response>
        /// <response code="404">Projeto não encontrado.</response>
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(typeof(RespostaPadrao<string>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status404NotFound)]
        public IActionResult Deletar(int id)
        {
            var projeto = ObterProjetoOuLancarErro(id);
            _projetoRepository.Deletar(projeto);

            return Ok(RespostaPadrao<string>.Ok(
                "Projeto excluído com sucesso.",
                $"Projeto ID {id} ({projeto.NomeDoProjeto}) removido."));
        }

        private Projeto ObterProjetoOuLancarErro(int id)
        {
            if (id <= 0)
            {
                throw new RegraNegocioException("O ID do projeto deve ser um número inteiro positivo.");
            }

            return _projetoRepository.BuscarPorId(id)
                ?? throw new RecursoNaoEncontradoException($"Projeto com ID {id} não foi encontrado.");
        }

        private static ProjetoRespostaDto MapearParaDto(Projeto p) => new()
        {
            Id = p.Id,
            NomeDoProjeto = p.NomeDoProjeto,
            Area = p.Area,
            Status = p.Status,
            Descricao = p.Descricao,
            DataInicio = p.DataInicio,
            DataCriacao = p.DataCriacao
        };
    }
}

