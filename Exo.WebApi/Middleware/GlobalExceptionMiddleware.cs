using System.Net;
using System.Text.Json;
using Exo.WebApi.DTOs;
using Exo.WebApi.Exceptions;

namespace Exo.WebApi.Middleware
{
    /// <summary>
    /// Middleware global responsável por capturar exceções lançadas na aplicação
    /// e convertê-las em respostas HTTP padronizadas com os status codes adequados.
    /// </summary>
    public class GlobalExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalExceptionMiddleware> _logger;
        private readonly IHostEnvironment _env;

        public GlobalExceptionMiddleware(
            RequestDelegate next,
            ILogger<GlobalExceptionMiddleware> logger,
            IHostEnvironment env)
        {
            _next = next;
            _logger = logger;
            _env = env;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                await TratarExcecaoAsync(context, ex);
            }
        }

        private async Task TratarExcecaoAsync(HttpContext context, Exception ex)
        {
            var (statusCode, mensagem) = ex switch
            {
                RecursoNaoEncontradoException => (HttpStatusCode.NotFound, ex.Message),
                RegraNegocioException => (HttpStatusCode.BadRequest, ex.Message),
                ConflitoException => (HttpStatusCode.Conflict, ex.Message),
                AcessoNegadoException => (HttpStatusCode.Forbidden, ex.Message),
                UnauthorizedAccessException => (HttpStatusCode.Unauthorized, ex.Message),
                _ => (HttpStatusCode.InternalServerError, "Ocorreu um erro interno inesperado ao processar a requisição.")
            };

            if (statusCode == HttpStatusCode.InternalServerError)
            {
                _logger.LogError(ex, "Exceção não tratada: {Message}", ex.Message);
            }
            else
            {
                _logger.LogWarning("Exceção de negócio ({StatusCode}): {Message}", (int)statusCode, ex.Message);
            }

            context.Response.ContentType = "application/json; charset=utf-8";
            context.Response.StatusCode = (int)statusCode;

            var resposta = new RespostaErro
            {
                Sucesso = false,
                StatusCode = (int)statusCode,
                Mensagem = mensagem,
                Erros = new List<string> { ex.Message },
                Detalhes = _env.IsDevelopment() && statusCode == HttpStatusCode.InternalServerError
                    ? ex.StackTrace
                    : null,
                Timestamp = DateTime.UtcNow
            };

            var json = JsonSerializer.Serialize(resposta, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            await context.Response.WriteAsync(json);
        }
    }
}

