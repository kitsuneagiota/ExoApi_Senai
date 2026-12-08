using System.Security.Claims;
using Exo.WebApi.DTOs;
using Exo.WebApi.Exceptions;
using Exo.WebApi.Models;
using Exo.WebApi.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Exo.WebApi.Controllers
{
    /// <summary>
    /// Controlador responsável pelo gerenciamento de usuários e controle de permissões.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [Produces("application/json", "application/xml")]
    public class UsuariosController : ControllerBase
    {
        private readonly IUsuarioRepository _usuarioRepository;
        private readonly IPasswordHasher<Usuario> _passwordHasher;

        public UsuariosController(
            IUsuarioRepository usuarioRepository,
            IPasswordHasher<Usuario> passwordHasher)
        {
            _usuarioRepository = usuarioRepository;
            _passwordHasher = passwordHasher;
        }

        /// <summary>
        /// Lista todos os usuários cadastrados (sem expor hashes de senha). Restrito a Administradores.
        /// </summary>
        /// <returns>Lista de usuários.</returns>
        /// <response code="200">Lista de usuários retornada com sucesso.</response>
        /// <response code="401">Usuário não autenticado.</response>
        /// <response code="403">Acesso permitido somente para administradores.</response>
        [HttpGet]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(typeof(RespostaPadrao<List<UsuarioRespostaDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status403Forbidden)]
        public IActionResult Listar()
        {
            var usuarios = _usuarioRepository.Listar()
                .Select(MapearParaDto)
                .ToList();

            return Ok(RespostaPadrao<List<UsuarioRespostaDto>>.Ok(
                $"{usuarios.Count} usuário(s) encontrado(s).",
                usuarios));
        }

        /// <summary>
        /// Busca os dados de um usuário por ID. Usuários comuns só podem consultar seu próprio perfil.
        /// </summary>
        /// <param name="id">ID do usuário.</param>
        /// <returns>Dados públicos do usuário.</returns>
        /// <response code="200">Usuário encontrado com sucesso.</response>
        /// <response code="401">Usuário não autenticado.</response>
        /// <response code="403">Usuário comum tentando acessar perfil de outro usuário.</response>
        /// <response code="404">Usuário não encontrado.</response>
        [HttpGet("{id:int}")]
        [Authorize]
        [ProducesResponseType(typeof(RespostaPadrao<UsuarioRespostaDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status404NotFound)]
        public IActionResult BuscarPorId(int id)
        {
            ValidarAcessoAoUsuario(id);
            var usuario = ObterUsuarioOuLancarErro(id);
            return Ok(RespostaPadrao<UsuarioRespostaDto>.Ok("Usuário encontrado com sucesso.", MapearParaDto(usuario)));
        }

        /// <summary>
        /// Cadastra um novo usuário com senha criptografada via hash seguro.
        /// Usuários anônimos ou comuns sempre são criados com perfil "Comum"; apenas "Admin" pode criar outro "Admin".
        /// </summary>
        /// <param name="dados">Dados do novo usuário.</param>
        /// <returns>Dados públicos do usuário cadastrado.</returns>
        /// <response code="201">Usuário cadastrado com sucesso.</response>
        /// <response code="400">Dados inválidos ou tipo de perfil desconhecido.</response>
        /// <response code="409">E-mail já cadastrado no sistema.</response>
        [HttpPost]
        [AllowAnonymous]
        [Consumes("application/json", "application/xml")]
        [ProducesResponseType(typeof(RespostaPadrao<UsuarioRespostaDto>), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status409Conflict)]
        public IActionResult Cadastrar([FromBody] UsuarioCriarDto dados)
        {
            var emailNormalizado = dados.Email.Trim().ToLower();
            if (_usuarioRepository.BuscarPorEmail(emailNormalizado) != null)
            {
                throw new ConflitoException($"O e-mail '{emailNormalizado}' já está cadastrado.");
            }

            string tipoFinal = ResolverTipoPermitido(dados.Tipo, padrao: "Comum");

            var novoUsuario = new Usuario
            {
                Nome = dados.Nome.Trim(),
                Email = emailNormalizado,
                Tipo = tipoFinal
            };
            novoUsuario.SenhaHash = _passwordHasher.HashPassword(novoUsuario, dados.Senha);

            var criado = _usuarioRepository.Cadastrar(novoUsuario);
            return CreatedAtAction(
                nameof(BuscarPorId),
                new { id = criado.Id },
                RespostaPadrao<UsuarioRespostaDto>.Ok(
                    "Usuário cadastrado com sucesso.",
                    MapearParaDto(criado),
                    StatusCodes.Status201Created));
        }

        /// <summary>
        /// Atualiza os dados de um usuário existente (PUT).
        /// </summary>
        /// <param name="id">ID do usuário.</param>
        /// <param name="dados">Novos dados do usuário.</param>
        /// <returns>Usuário atualizado.</returns>
        [HttpPut("{id:int}")]
        [Authorize]
        [Consumes("application/json", "application/xml")]
        [ProducesResponseType(typeof(RespostaPadrao<UsuarioRespostaDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status409Conflict)]
        public IActionResult Atualizar(int id, [FromBody] UsuarioAtualizarDto dados)
        {
            ValidarAcessoAoUsuario(id);
            var usuario = ObterUsuarioOuLancarErro(id);

            var emailNormalizado = dados.Email.Trim().ToLower();
            var existente = _usuarioRepository.BuscarPorEmail(emailNormalizado);
            if (existente != null && existente.Id != id)
            {
                throw new ConflitoException($"O e-mail '{emailNormalizado}' já pertence a outro usuário.");
            }

            usuario.Nome = dados.Nome.Trim();
            usuario.Email = emailNormalizado;

            if (!string.IsNullOrWhiteSpace(dados.Senha))
            {
                usuario.SenhaHash = _passwordHasher.HashPassword(usuario, dados.Senha);
            }

            if (!string.IsNullOrWhiteSpace(dados.Tipo))
            {
                usuario.Tipo = ResolverTipoPermitido(dados.Tipo, padrao: usuario.Tipo);
            }

            var atualizado = _usuarioRepository.Atualizar(usuario);
            return Ok(RespostaPadrao<UsuarioRespostaDto>.Ok("Usuário atualizado com sucesso.", MapearParaDto(atualizado)));
        }

        /// <summary>
        /// Atualiza parcialmente um usuário existente (PATCH).
        /// </summary>
        /// <param name="id">ID do usuário.</param>
        /// <param name="dados">Campos opcionais a atualizar.</param>
        /// <returns>Usuário atualizado.</returns>
        [HttpPatch("{id:int}")]
        [Authorize]
        [Consumes("application/json", "application/xml")]
        [ProducesResponseType(typeof(RespostaPadrao<UsuarioRespostaDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status409Conflict)]
        public IActionResult AtualizarParcial(int id, [FromBody] UsuarioAtualizarParcialDto dados)
        {
            if (dados.Nome == null && dados.Email == null && dados.Senha == null && dados.Tipo == null)
            {
                throw new RegraNegocioException("Informe pelo menos um campo para atualização parcial.");
            }

            ValidarAcessoAoUsuario(id);
            var usuario = ObterUsuarioOuLancarErro(id);

            if (dados.Nome != null)
            {
                usuario.Nome = dados.Nome.Trim();
            }

            if (dados.Email != null)
            {
                var emailNormalizado = dados.Email.Trim().ToLower();
                var existente = _usuarioRepository.BuscarPorEmail(emailNormalizado);
                if (existente != null && existente.Id != id)
                {
                    throw new ConflitoException($"O e-mail '{emailNormalizado}' já pertence a outro usuário.");
                }
                usuario.Email = emailNormalizado;
            }

            if (dados.Senha != null)
            {
                usuario.SenhaHash = _passwordHasher.HashPassword(usuario, dados.Senha);
            }

            if (dados.Tipo != null)
            {
                usuario.Tipo = ResolverTipoPermitido(dados.Tipo, padrao: usuario.Tipo);
            }

            var atualizado = _usuarioRepository.Atualizar(usuario);
            return Ok(RespostaPadrao<UsuarioRespostaDto>.Ok("Usuário atualizado parcialmente com sucesso.", MapearParaDto(atualizado)));
        }

        /// <summary>
        /// Exclui um usuário do sistema. Operação restrita a Administradores autenticados.
        /// </summary>
        /// <param name="id">ID do usuário a ser excluído.</param>
        /// <returns>Confirmação da exclusão.</returns>
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(typeof(RespostaPadrao<string>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status404NotFound)]
        public IActionResult Deletar(int id)
        {
            var usuario = ObterUsuarioOuLancarErro(id);

            var idAutenticado = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(idAutenticado, out int meuId) && meuId == id)
            {
                throw new RegraNegocioException("Não é permitido excluir o próprio usuário administrador autenticado.");
            }

            _usuarioRepository.Deletar(usuario);
            return Ok(RespostaPadrao<string>.Ok("Usuário excluído com sucesso.", $"Usuário ID {id} ({usuario.Email}) removido."));
        }

        private Usuario ObterUsuarioOuLancarErro(int id)
        {
            if (id <= 0)
            {
                throw new RegraNegocioException("O ID do usuário deve ser um número inteiro positivo.");
            }

            return _usuarioRepository.BuscarPorId(id)
                ?? throw new RecursoNaoEncontradoException($"Usuário com ID {id} não foi encontrado.");
        }

        private void ValidarAcessoAoUsuario(int idAlvo)
        {
            if (User.IsInRole("Admin"))
            {
                return;
            }

            var idLogado = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(idLogado, out int idAtual) || idAtual != idAlvo)
            {
                throw new AcessoNegadoException("Você não tem permissão para acessar ou alterar dados de outro usuário.");
            }
        }

        private string ResolverTipoPermitido(string? tipoSolicitado, string padrao)
        {
            if (string.IsNullOrWhiteSpace(tipoSolicitado))
            {
                return padrao;
            }

            var normalizado = tipoSolicitado.Trim();
            if (!normalizado.Equals("Admin", StringComparison.OrdinalIgnoreCase) &&
                !normalizado.Equals("Comum", StringComparison.OrdinalIgnoreCase))
            {
                throw new RegraNegocioException("O campo Tipo deve ser 'Admin' ou 'Comum'.");
            }

            bool ehAdminSolicitado = normalizado.Equals("Admin", StringComparison.OrdinalIgnoreCase);
            if (ehAdminSolicitado && !(User?.Identity?.IsAuthenticated == true && User.IsInRole("Admin")))
            {
                throw new AcessoNegadoException("Apenas administradores autenticados podem atribuir o perfil 'Admin'.");
            }

            return ehAdminSolicitado ? "Admin" : "Comum";
        }

        private static UsuarioRespostaDto MapearParaDto(Usuario u) => new()
        {
            Id = u.Id,
            Nome = u.Nome,
            Email = u.Email,
            Tipo = u.Tipo
        };
    }
}

