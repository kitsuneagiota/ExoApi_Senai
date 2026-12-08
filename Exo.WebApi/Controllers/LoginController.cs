using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Exo.WebApi.DTOs;
using Exo.WebApi.Models;
using Exo.WebApi.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace Exo.WebApi.Controllers
{
    /// <summary>
    /// Controlador responsável pela autenticação de usuários e emissão de tokens JWT.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [Produces("application/json", "application/xml")]
    public class LoginController : ControllerBase
    {
        private readonly IUsuarioRepository _usuarioRepository;
        private readonly IPasswordHasher<Usuario> _passwordHasher;
        private readonly IConfiguration _configuration;

        public LoginController(
            IUsuarioRepository usuarioRepository,
            IPasswordHasher<Usuario> passwordHasher,
            IConfiguration configuration)
        {
            _usuarioRepository = usuarioRepository;
            _passwordHasher = passwordHasher;
            _configuration = configuration;
        }

        /// <summary>
        /// Autentica um usuário com e-mail e senha e retorna um token JWT Bearer válido.
        /// </summary>
        /// <param name="dados">Credenciais de acesso (e-mail e senha).</param>
        /// <returns>Token JWT, data de expiração e dados básicos do usuário.</returns>
        /// <response code="200">Login realizado com sucesso. Retorna o token JWT.</response>
        /// <response code="400">Dados da requisição inválidos.</response>
        /// <response code="401">E-mail ou senha inválidos.</response>
        [HttpPost]
        [AllowAnonymous]
        [Consumes("application/json", "application/xml")]
        [ProducesResponseType(typeof(RespostaPadrao<LoginRespostaDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(RespostaErro), StatusCodes.Status401Unauthorized)]
        public IActionResult Login([FromBody] LoginRequisicaoDto dados)
        {
            var usuario = _usuarioRepository.BuscarPorEmail(dados.Email);
            if (usuario == null)
            {
                throw new UnauthorizedAccessException("E-mail ou senha inválidos.");
            }

            var verificacao = _passwordHasher.VerifyHashedPassword(usuario, usuario.SenhaHash, dados.Senha);
            if (verificacao == PasswordVerificationResult.Failed)
            {
                throw new UnauthorizedAccessException("E-mail ou senha inválidos.");
            }

            var expiracao = DateTime.UtcNow.AddHours(2);
            var token = GerarTokenJwt(usuario, expiracao);

            var resposta = new LoginRespostaDto
            {
                Token = token,
                Expiracao = expiracao,
                Usuario = new UsuarioRespostaDto
                {
                    Id = usuario.Id,
                    Nome = usuario.Nome,
                    Email = usuario.Email,
                    Tipo = usuario.Tipo
                }
            };

            return Ok(RespostaPadrao<LoginRespostaDto>.Ok("Autenticação realizada com sucesso.", resposta));
        }

        private string GerarTokenJwt(Usuario usuario, DateTime expiracao)
        {
            var jwtKey = _configuration["Jwt:Key"]
                ?? throw new InvalidOperationException("Chave JWT (Jwt:Key) não configurada.");
            var issuer = _configuration["Jwt:Issuer"] ?? "ExoApi";
            var audience = _configuration["Jwt:Audience"] ?? "ExoApi.Clients";

            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, usuario.Email),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
                new Claim(ClaimTypes.Name, usuario.Nome),
                new Claim(ClaimTypes.Email, usuario.Email),
                new Claim(ClaimTypes.Role, usuario.Tipo)
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires: expiracao,
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}

