# ExoApi - API de Gerenciamento de Projetos

API RESTful desenvolvida em **C# (.NET 8 / ASP.NET Core Web API)** utilizando arquitetura em camadas, **Entity Framework Core**, **autenticação JWT**, **controle de autorização por perfil (`Admin` / `Comum`)**, **tratamento global de exceções**, suporte aos formatos **JSON e XML**, e documentação interativa via **Swagger (OpenAPI)**.

---

## Estrutura do Projeto (Arquitetura em Camadas)

```text
ExoApi/
├── ExoApi.sln                         # Solução .NET
├── ExoApi.postman_collection.json     # Coleção pronta para importar no Postman/Insomnia
├── database/
│   └── db_exoapi.sql                  # Script DDL/DML para SQL Server (SSMS / Azure Data Studio)
├── Exo.WebApi/                        # Projeto principal da API
│   ├── Contexts/ExoContext.cs         # Contexto Entity Framework Core (SQLite / SQL Server)
│   ├── Controllers/                   # Controladores HTTP (MVC / Web API)
│   │   ├── LoginController.cs
│   │   ├── ProjetosController.cs
│   │   └── UsuariosController.cs
│   ├── Data/DbInitializer.cs          # Criação e carga inicial segura de dados
│   ├── DTOs/                          # Objetos de transferência (entrada/saída sem expor senhas)
│   ├── Exceptions/ApiExceptions.cs    # Exceções customizadas de negócio/domínio
│   ├── Middleware/GlobalExceptionMiddleware.cs # Captura e tratamento centralizado de exceções
│   ├── Models/                        # Entidades de domínio (Projeto, Usuario)
│   ├── Repositories/                  # Interfaces e implementações da camada de dados
│   ├── appsettings.json               # Configurações de banco e JWT
│   └── Program.cs                     # Pipeline, DI, Swagger, Auth e XML/JSON
└── Exo.WebApi.Tests/                  # Testes automatizados de integração ponta a ponta (xUnit)
```

---

## Tecnologias Utilizadas

- **.NET 8 / ASP.NET Core Web API**
- **Entity Framework Core 8** (com suporte a **SQL Server** e **SQLite**)
- **JWT Bearer Authentication** (`Microsoft.AspNetCore.Authentication.JwtBearer`)
- **Hash de Senha PBKDF2** (`IPasswordHasher<Usuario>`)
- **Swagger / OpenAPI** (`Swashbuckle.AspNetCore`)
- **Negociação de Conteúdo JSON e XML** (`AddXmlSerializerFormatters`)
- **xUnit + WebApplicationFactory** para testes de integração

---

## Credenciais Padrão (Seed Inicial)

Ao iniciar a API pela primeira vez, dois usuários são criados automaticamente com senha criptografada:

| Perfil | E-mail | Senha | Permissões |
| :--- | :--- | :--- | :--- |
| **Admin** | `admin@exoapi.com` | `Admin@123` | Acesso total (inclui `DELETE` e gestão de usuários) |
| **Comum** | `usuario@exoapi.com` | `User@123` | Leitura e criação/edição de projetos (`POST`, `PUT`, `PATCH`), sem permissão para `DELETE` |

---

## Como Executar Localmente

### 1. Modo Imediato (SQLite — sem precisar configurar servidor SQL)
Na pasta `ExoApi`:
```powershell
dotnet restore
dotnet run --project Exo.WebApi
```
Acesse o Swagger no navegador:
- `http://localhost:5063/swagger`

### 2. Modo SQL Server (SSMS / Azure Data Studio)
1. Execute o script [`database/db_exoapi.sql`](database/db_exoapi.sql) no SQL Server Management Studio (SSMS) ou Azure Data Studio.
2. Em `Exo.WebApi/appsettings.json`, altere `"DatabaseProvider"` de `"Sqlite"` para `"SqlServer"` e ajuste `"SqlServerConnection"` se necessário (ex.: `Server=localhost\\SQLEXPRESS;...` ou `Server=localhost;...`).
3. Execute `dotnet run --project Exo.WebApi`.

---

## Como Rodar os Testes Automatizados

Na pasta `ExoApi`:
```powershell
dotnet test
```

---

## Resumo dos Endpoints

| Método | Rota | Autenticação / Perfil | Descrição |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/login` | Pública | Autentica e retorna o Token JWT |
| `GET` | `/api/projetos` | Pública | Lista projetos (filtros `?area=...&status=...`) |
| `GET` | `/api/projetos/{id}` | Pública | Busca projeto por ID (`404` se não existir) |
| `POST` | `/api/projetos` | Autenticado (`Admin` ou `Comum`) | Cadastra novo projeto (`201 Created`) |
| `PUT` | `/api/projetos/{id}` | Autenticado (`Admin` ou `Comum`) | Atualiza projeto completo (`200 OK`) |
| `PATCH` | `/api/projetos/{id}` | Autenticado (`Admin` ou `Comum`) | Atualiza parcialmente um projeto (`200 OK`) |
| `DELETE` | `/api/projetos/{id}` | Restrito a **`Admin`** | Exclui projeto (`403` se for `Comum`) |
| `GET` | `/api/usuarios` | Restrito a **`Admin`** | Lista usuários sem expor senha |
| `GET` | `/api/usuarios/{id}` | Autenticado (próprio ID ou `Admin`) | Consulta usuário específico |
| `POST` | `/api/usuarios` | Pública (cria `Comum`) / `Admin` (pode criar `Admin`) | Cadastra usuário com senha em hash |
| `PUT` | `/api/usuarios/{id}` | Autenticado (próprio ID ou `Admin`) | Atualiza usuário |
| `PATCH` | `/api/usuarios/{id}` | Autenticado (próprio ID ou `Admin`) | Atualização parcial de usuário |
| `DELETE` | `/api/usuarios/{id}` | Restrito a **`Admin`** | Remove usuário |

