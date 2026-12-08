-- =============================================================================
-- Script de Criação do Banco de Dados - ExoApi (SQL Server / SSMS / Azure Data Studio)
-- Atividade: Gerenciamento de Projetos
-- =============================================================================

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'ExoApi')
BEGIN
    CREATE DATABASE ExoApi;
END
GO

USE ExoApi;
GO

-- =============================================================================
-- Tabela: Projetos
-- =============================================================================
IF OBJECT_ID(N'dbo.Projetos', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Projetos (
        Id INT PRIMARY KEY IDENTITY(1,1),
        NomeDoProjeto VARCHAR(150) NOT NULL UNIQUE,
        Area VARCHAR(100) NOT NULL,
        Status BIT NOT NULL DEFAULT 0,
        Descricao VARCHAR(500) NULL,
        DataInicio DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        DataCriacao DATETIME2 NOT NULL DEFAULT GETUTCDATE()
    );
END
GO

-- =============================================================================
-- Tabela: Usuarios
-- Obs.: A aplicação ASP.NET Core armazena SenhaHash usando PBKDF2 (PasswordHasher).
-- Ao iniciar a API apontando para SQL Server, o DbInitializer cria os usuários
-- padrão (admin@exoapi.com / Admin@123 e usuario@exoapi.com / User@123) caso
-- a tabela Usuarios esteja vazia.
-- =============================================================================
IF OBJECT_ID(N'dbo.Usuarios', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Usuarios (
        Id INT PRIMARY KEY IDENTITY(1,1),
        Nome VARCHAR(100) NOT NULL,
        Email VARCHAR(255) NOT NULL UNIQUE,
        SenhaHash NVARCHAR(MAX) NOT NULL,
        Tipo VARCHAR(30) NOT NULL DEFAULT 'Comum'
    );
END
GO

-- =============================================================================
-- Carga inicial opcional de Projetos de exemplo
-- =============================================================================
IF NOT EXISTS (SELECT 1 FROM dbo.Projetos)
BEGIN
    INSERT INTO dbo.Projetos (NomeDoProjeto, Area, Status, Descricao, DataInicio)
    VALUES
        ('Sistema de Gestão Acadêmica', 'Educação', 1, 'Plataforma integrada para acompanhamento de turmas e notas.', '2026-02-01'),
        ('Portal de Automação Industrial', 'Tecnologia', 0, 'Dashboard IoT para monitoramento de sensores em tempo real.', '2026-04-15'),
        ('App Controle de Estoque', 'Logística', 1, 'Aplicativo mobile para conferência de entrada e saída de insumos.', '2026-03-10');
END
GO

-- Consultas úteis para conferência no SSMS / Azure Data Studio:
SELECT Id, NomeDoProjeto, Area, Status, Descricao, DataInicio, DataCriacao FROM dbo.Projetos;
SELECT Id, Nome, Email, Tipo FROM dbo.Usuarios;
GO

