using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using Exo.WebApi.DTOs;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Exo.WebApi.Tests
{
    public class ExoApiFactory : WebApplicationFactory<Program>, IDisposable
    {
        private readonly string _dbPath = Path.Combine(
            Path.GetTempPath(),
            $"exoapi_test_{Guid.NewGuid():N}.db");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["DatabaseProvider"] = "Sqlite",
                    ["ConnectionStrings:SqliteConnection"] = $"Data Source={_dbPath}"
                });
            });
        }

        public new void Dispose()
        {
            base.Dispose();
            try
            {
                if (File.Exists(_dbPath))
                {
                    File.Delete(_dbPath);
                }
            }
            catch
            {
                // Ignora bloqueio transitório de arquivo no teardown do teste
            }
        }
    }

    public class ApiIntegrationTests : IClassFixture<ExoApiFactory>
    {
        private readonly HttpClient _client;
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public ApiIntegrationTests(ExoApiFactory factory)
        {
            _client = factory.CreateClient();
        }

        private async Task<string> ObterTokenAsync(string email, string senha)
        {
            var resp = await _client.PostAsJsonAsync("/api/login", new LoginRequisicaoDto
            {
                Email = email,
                Senha = senha
            });
            resp.EnsureSuccessStatusCode();
            var payload = await resp.Content.ReadFromJsonAsync<RespostaPadrao<LoginRespostaDto>>(JsonOptions);
            Assert.NotNull(payload?.Dados?.Token);
            return payload!.Dados!.Token;
        }

        private HttpRequestMessage CriarRequisicaoAutenticada(
            HttpMethod metodo,
            string url,
            string token,
            object? body = null)
        {
            var req = new HttpRequestMessage(metodo, url);
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            if (body != null)
            {
                req.Content = JsonContent.Create(body);
            }
            return req;
        }

        [Fact]
        public async Task Swagger_DeveEstarDisponivelEDocumentado()
        {
            var resp = await _client.GetAsync("/swagger/v1/swagger.json");
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

            var conteudo = await resp.Content.ReadAsStringAsync();
            Assert.Contains("/api/Projetos", conteudo);
            Assert.Contains("/api/Usuarios", conteudo);
            Assert.Contains("/api/Login", conteudo);
            Assert.Contains("Bearer", conteudo);
        }

        [Fact]
        public async Task Projetos_GetJsonEXml_ETratamentoDeErros()
        {
            // GET JSON
            var respJson = await _client.GetAsync("/api/projetos");
            Assert.Equal(HttpStatusCode.OK, respJson.StatusCode);
            var lista = await respJson.Content.ReadFromJsonAsync<RespostaPadrao<List<ProjetoRespostaDto>>>(JsonOptions);
            Assert.NotNull(lista);
            Assert.True(lista!.Sucesso);
            Assert.True(lista.Dados!.Count >= 3);

            // GET com filtro por área
            var respFiltro = await _client.GetAsync("/api/projetos?area=Tecnologia&status=false");
            Assert.Equal(HttpStatusCode.OK, respFiltro.StatusCode);
            var filtrados = await respFiltro.Content.ReadFromJsonAsync<RespostaPadrao<List<ProjetoRespostaDto>>>(JsonOptions);
            Assert.NotNull(filtrados?.Dados);
            Assert.All(filtrados!.Dados!, p =>
            {
                Assert.Contains("Tecnologia", p.Area);
                Assert.False(p.Status);
            });

            // GET XML (Content Negotiation)
            var reqXml = new HttpRequestMessage(HttpMethod.Get, "/api/projetos");
            reqXml.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/xml"));
            var respXml = await _client.SendAsync(reqXml);
            Assert.Equal(HttpStatusCode.OK, respXml.StatusCode);
            Assert.Contains("xml", respXml.Content.Headers.ContentType?.MediaType ?? string.Empty);
            var xmlStr = await respXml.Content.ReadAsStringAsync();
            var doc = XDocument.Parse(xmlStr);
            Assert.NotNull(doc.Root);

            // GET por ID inexistente -> 404
            var resp404 = await _client.GetAsync("/api/projetos/99999");
            Assert.Equal(HttpStatusCode.NotFound, resp404.StatusCode);

            // GET por ID inválido (<= 0) -> 400
            var resp400 = await _client.GetAsync("/api/projetos/0");
            Assert.Equal(HttpStatusCode.BadRequest, resp400.StatusCode);
        }

        [Fact]
        public async Task Login_CredenciaisInvalidas_DeveRetornar401()
        {
            var resp = await _client.PostAsJsonAsync("/api/login", new LoginRequisicaoDto
            {
                Email = "admin@exoapi.com",
                Senha = "SenhaIncorreta123"
            });

            Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
            var erro = await resp.Content.ReadFromJsonAsync<RespostaErro>(JsonOptions);
            Assert.NotNull(erro);
            Assert.False(erro!.Sucesso);
            Assert.Equal(401, erro.StatusCode);
        }

        [Fact]
        public async Task Projetos_FluxoCompleto_PostPutPatchDelete_EControleDeAcesso()
        {
            // 1. POST sem token -> 401 Unauthorized
            var semAuth = await _client.PostAsJsonAsync("/api/projetos", new ProjetoCriarDto
            {
                NomeDoProjeto = "Projeto Bloqueado",
                Area = "Segurança",
                Status = true
            });
            Assert.Equal(HttpStatusCode.Unauthorized, semAuth.StatusCode);

            var tokenComum = await ObterTokenAsync("usuario@exoapi.com", "User@123");
            var tokenAdmin = await ObterTokenAsync("admin@exoapi.com", "Admin@123");

            // 2. POST inválido -> 400 BadRequest
            var postInvalido = CriarRequisicaoAutenticada(HttpMethod.Post, "/api/projetos", tokenComum, new
            {
                nomeDoProjeto = "A",
                area = ""
            });
            var respInvalido = await _client.SendAsync(postInvalido);
            Assert.Equal(HttpStatusCode.BadRequest, respInvalido.StatusCode);

            // 3. POST válido com usuário Comum -> 201 Created
            var nomeUnico = $"Projeto Integrado {Guid.NewGuid():N}"[..32];
            var postValido = CriarRequisicaoAutenticada(HttpMethod.Post, "/api/projetos", tokenComum, new ProjetoCriarDto
            {
                NomeDoProjeto = nomeUnico,
                Area = "Inovação",
                Status = false,
                Descricao = "Descrição inicial"
            });
            var respCriado = await _client.SendAsync(postValido);
            Assert.Equal(HttpStatusCode.Created, respCriado.StatusCode);
            Assert.NotNull(respCriado.Headers.Location);
            var criado = await respCriado.Content.ReadFromJsonAsync<RespostaPadrao<ProjetoRespostaDto>>(JsonOptions);
            int idCriado = criado!.Dados!.Id;

            // 4. POST duplicado -> 409 Conflict
            var postDuplicado = CriarRequisicaoAutenticada(HttpMethod.Post, "/api/projetos", tokenComum, new ProjetoCriarDto
            {
                NomeDoProjeto = nomeUnico,
                Area = "Inovação",
                Status = true
            });
            var respDuplicado = await _client.SendAsync(postDuplicado);
            Assert.Equal(HttpStatusCode.Conflict, respDuplicado.StatusCode);

            // 5. PUT atualização completa -> 200 OK
            var putReq = CriarRequisicaoAutenticada(HttpMethod.Put, $"/api/projetos/{idCriado}", tokenComum, new ProjetoAtualizarDto
            {
                NomeDoProjeto = $"{nomeUnico} v2",
                Area = "Engenharia",
                Status = true,
                Descricao = "Atualizado via PUT"
            });
            var respPut = await _client.SendAsync(putReq);
            Assert.Equal(HttpStatusCode.OK, respPut.StatusCode);
            var atualizadoPut = await respPut.Content.ReadFromJsonAsync<RespostaPadrao<ProjetoRespostaDto>>(JsonOptions);
            Assert.Equal("Engenharia", atualizadoPut!.Dados!.Area);
            Assert.True(atualizadoPut.Dados.Status);

            // 6. PATCH vazio -> 400 BadRequest
            var patchVazio = CriarRequisicaoAutenticada(HttpMethod.Patch, $"/api/projetos/{idCriado}", tokenComum, new { });
            var respPatchVazio = await _client.SendAsync(patchVazio);
            Assert.Equal(HttpStatusCode.BadRequest, respPatchVazio.StatusCode);

            // 7. PATCH parcial (apenas Status) -> 200 OK preservando os demais campos
            var patchValido = CriarRequisicaoAutenticada(HttpMethod.Patch, $"/api/projetos/{idCriado}", tokenComum, new
            {
                status = false
            });
            var respPatch = await _client.SendAsync(patchValido);
            Assert.Equal(HttpStatusCode.OK, respPatch.StatusCode);
            var atualizadoPatch = await respPatch.Content.ReadFromJsonAsync<RespostaPadrao<ProjetoRespostaDto>>(JsonOptions);
            Assert.False(atualizadoPatch!.Dados!.Status);
            Assert.Equal("Engenharia", atualizadoPatch.Dados.Area);

            // 8. DELETE sem token -> 401 Unauthorized
            var delSemAuth = await _client.DeleteAsync($"/api/projetos/{idCriado}");
            Assert.Equal(HttpStatusCode.Unauthorized, delSemAuth.StatusCode);

            // 9. DELETE com usuário Comum -> 403 Forbidden
            var delComum = CriarRequisicaoAutenticada(HttpMethod.Delete, $"/api/projetos/{idCriado}", tokenComum);
            var respDelComum = await _client.SendAsync(delComum);
            Assert.Equal(HttpStatusCode.Forbidden, respDelComum.StatusCode);

            // 10. DELETE com usuário Admin -> 200 OK e GET subsequente -> 404 NotFound
            var delAdmin = CriarRequisicaoAutenticada(HttpMethod.Delete, $"/api/projetos/{idCriado}", tokenAdmin);
            var respDelAdmin = await _client.SendAsync(delAdmin);
            Assert.Equal(HttpStatusCode.OK, respDelAdmin.StatusCode);

            var getAposDelete = await _client.GetAsync($"/api/projetos/{idCriado}");
            Assert.Equal(HttpStatusCode.NotFound, getAposDelete.StatusCode);
        }

        [Fact]
        public async Task Projetos_PostEmXml_DeveFuncionarERetornarXml()
        {
            var tokenAdmin = await ObterTokenAsync("admin@exoapi.com", "Admin@123");
            var nomeXml = $"Projeto XML {Guid.NewGuid():N}"[..24];
            var xmlBody = $@"<?xml version=""1.0"" encoding=""utf-8""?>
<ProjetoCriarDto>
  <NomeDoProjeto>{nomeXml}</NomeDoProjeto>
  <Area>Integração XML</Area>
  <Status>true</Status>
  <Descricao>Criado enviando XML</Descricao>
</ProjetoCriarDto>";

            var req = new HttpRequestMessage(HttpMethod.Post, "/api/projetos");
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenAdmin);
            req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/xml"));
            req.Content = new StringContent(xmlBody, Encoding.UTF8, "application/xml");

            var resp = await _client.SendAsync(req);
            Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
            Assert.Contains("xml", resp.Content.Headers.ContentType?.MediaType ?? string.Empty);

            var xmlResp = await resp.Content.ReadAsStringAsync();
            Assert.Contains(nomeXml, xmlResp);
        }

        [Fact]
        public async Task Usuarios_RBAC_ProtecaoDeDados_EPrevencaoDeEscaladaDePrivilegio()
        {
            var tokenComum = await ObterTokenAsync("usuario@exoapi.com", "User@123");
            var tokenAdmin = await ObterTokenAsync("admin@exoapi.com", "Admin@123");

            // 1. GET /api/usuarios sem token -> 401
            var getSemAuth = await _client.GetAsync("/api/usuarios");
            Assert.Equal(HttpStatusCode.Unauthorized, getSemAuth.StatusCode);

            // 2. GET /api/usuarios com Comum -> 403
            var getComum = CriarRequisicaoAutenticada(HttpMethod.Get, "/api/usuarios", tokenComum);
            var respGetComum = await _client.SendAsync(getComum);
            Assert.Equal(HttpStatusCode.Forbidden, respGetComum.StatusCode);

            // 3. GET /api/usuarios com Admin -> 200 e nunca expõe senhaHash
            var getAdmin = CriarRequisicaoAutenticada(HttpMethod.Get, "/api/usuarios", tokenAdmin);
            var respGetAdmin = await _client.SendAsync(getAdmin);
            Assert.Equal(HttpStatusCode.OK, respGetAdmin.StatusCode);
            var bodyAdmin = await respGetAdmin.Content.ReadAsStringAsync();
            Assert.DoesNotContain("senhaHash", bodyAdmin, StringComparison.OrdinalIgnoreCase);

            // 4. Cadastro anônimo tentando criar Admin -> 403 Forbidden
            var tentativaAdmin = await _client.PostAsJsonAsync("/api/usuarios", new UsuarioCriarDto
            {
                Nome = "Hacker",
                Email = $"hacker_{Guid.NewGuid():N}@teste.com",
                Senha = "Password123",
                Tipo = "Admin"
            });
            Assert.Equal(HttpStatusCode.Forbidden, tentativaAdmin.StatusCode);

            // 5. Cadastro público normal -> 201 Created, seguido de login com o novo usuário
            var novoEmail = $"aluno_{Guid.NewGuid():N}@exoapi.com";
            var cadastroResp = await _client.PostAsJsonAsync("/api/usuarios", new UsuarioCriarDto
            {
                Nome = "Aluno Teste",
                Email = novoEmail,
                Senha = "Aluno@123"
            });
            Assert.Equal(HttpStatusCode.Created, cadastroResp.StatusCode);
            var novoUsuario = await cadastroResp.Content.ReadFromJsonAsync<RespostaPadrao<UsuarioRespostaDto>>(JsonOptions);
            Assert.Equal("Comum", novoUsuario!.Dados!.Tipo);

            var tokenNovoUsuario = await ObterTokenAsync(novoEmail, "Aluno@123");
            Assert.False(string.IsNullOrWhiteSpace(tokenNovoUsuario));

            // 6. Usuário comum tentando acessar outro usuário (ID 1 = Admin) -> 403
            var acessoOutro = CriarRequisicaoAutenticada(HttpMethod.Get, "/api/usuarios/1", tokenNovoUsuario);
            var respAcessoOutro = await _client.SendAsync(acessoOutro);
            Assert.Equal(HttpStatusCode.Forbidden, respAcessoOutro.StatusCode);

            // 7. Admin consegue excluir o usuário criado -> 200
            var delUsuario = CriarRequisicaoAutenticada(HttpMethod.Delete, $"/api/usuarios/{novoUsuario.Dados.Id}", tokenAdmin);
            var respDelUsuario = await _client.SendAsync(delUsuario);
            Assert.Equal(HttpStatusCode.OK, respDelUsuario.StatusCode);
        }
    }
}

