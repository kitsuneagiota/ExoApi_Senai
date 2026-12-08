using System.Reflection;
using System.Text;
using System.Text.Json;
using Exo.WebApi.Contexts;
using Exo.WebApi.Data;
using Exo.WebApi.DTOs;
using Exo.WebApi.Middleware;
using Exo.WebApi.Models;
using Exo.WebApi.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Controladores com suporte a JSON e XML (negociação de conteúdo via headers Accept e Content-Type)
builder.Services
    .AddControllers()
    .AddXmlSerializerFormatters()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var erros = context.ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Valor inválido." : e.ErrorMessage)
                .ToList();

            var resposta = new RespostaErro
            {
                Sucesso = false,
                StatusCode = StatusCodes.Status400BadRequest,
                Mensagem = "Dados inválidos na requisição. Verifique os erros informados.",
                Erros = erros,
                Timestamp = DateTime.UtcNow
            };

            return new BadRequestObjectResult(resposta);
        };
    });

// Banco de dados: suporta SQLite (padrão local imediato) e SQL Server (SSMS / Azure Data Studio)
var databaseProvider = builder.Configuration["DatabaseProvider"] ?? "Sqlite";
builder.Services.AddDbContext<ExoContext>(options =>
{
    if (databaseProvider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
    {
        var conn = builder.Configuration.GetConnectionString("SqlServerConnection")
            ?? throw new InvalidOperationException("ConnectionString 'SqlServerConnection' não encontrada.");
        options.UseSqlServer(conn);
    }
    else
    {
        var conn = builder.Configuration.GetConnectionString("SqliteConnection") ?? "Data Source=ExoApi.db";
        options.UseSqlite(conn);
    }
});

// Injeção de dependência das camadas de repositório e segurança
builder.Services.AddScoped<IProjetoRepository, ProjetoRepository>();
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();

// Autenticação e Autorização via JWT Bearer
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Chave JWT (Jwt:Key) não configurada.");
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "ExoApi";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "ExoApi.Clients";

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };

        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json; charset=utf-8";

                var erro = new RespostaErro
                {
                    Sucesso = false,
                    StatusCode = StatusCodes.Status401Unauthorized,
                    Mensagem = "Acesso não autorizado. Faça login e envie um token Bearer válido.",
                    Erros = new List<string> { "Token JWT ausente, expirado ou inválido." },
                    Timestamp = DateTime.UtcNow
                };

                await context.Response.WriteAsync(JsonSerializer.Serialize(erro, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                }));
            },
            OnForbidden = async context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json; charset=utf-8";

                var erro = new RespostaErro
                {
                    Sucesso = false,
                    StatusCode = StatusCodes.Status403Forbidden,
                    Mensagem = "Permissão negada. Seu usuário não possui autorização para executar esta operação.",
                    Erros = new List<string> { "Perfil 'Admin' requerido ou acesso negado ao recurso." },
                    Timestamp = DateTime.UtcNow
                };

                await context.Response.WriteAsync(JsonSerializer.Serialize(erro, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                }));
            }
        };
    });

builder.Services.AddAuthorization();

// Documentação OpenAPI / Swagger com comentários XML e suporte a token JWT
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "ExoApi - Gerenciamento de Projetos",
        Version = "v1",
        Description = "API RESTful em camadas para cadastro, consulta, atualização e exclusão de projetos e usuários, com autenticação JWT e suporte a JSON/XML."
    });

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Insira apenas o token JWT gerado em POST /api/login (o prefixo 'Bearer ' será adicionado automaticamente)."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Inicialização automática do banco de dados e seed inicial
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ExoContext>();
    var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<Usuario>>();
    DbInitializer.Inicializar(context, hasher);
}

// Tratamento global de exceções (lançamento, captura e resposta padronizada)
app.UseMiddleware<GlobalExceptionMiddleware>();

// Habilita Swagger UI na raiz /swagger
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "ExoApi v1");
    options.RoutePrefix = "swagger";
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// Necessário para testes de integração com WebApplicationFactory<Program>
public partial class Program { }
