
IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = 'taskDb')
BEGIN
    CREATE DATABASE taskDb;
END
GO

USE taskDb;
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Clients')
BEGIN
    CREATE TABLE Clients (
        Id INT PRIMARY KEY IDENTITY(1,1),
        Name NVARCHAR(500) NOT NULL,
        Address NVARCHAR(500) NOT NULL,
        PostCode NVARCHAR(20) NULL,
        CONSTRAINT UQ_Clients_Name_Address UNIQUE (Name, Address)
    );
END
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'ActionLogs')
BEGIN
    CREATE TABLE ActionLogs (
        Id INT PRIMARY KEY IDENTITY(1,1),
        ClientId INT NULL,
        Action NVARCHAR(100) NOT NULL,
        Details NVARCHAR(1000) NULL,
        CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE(),
        CONSTRAINT FK_ActionLogs_Clients FOREIGN KEY (ClientId) 
            REFERENCES Clients(Id) ON DELETE SET NULL
    );
END
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'PostCodeCaches')
BEGIN
    CREATE TABLE PostCodeCaches (
        Id INT PRIMARY KEY IDENTITY(1,1),
        Address NVARCHAR(500) NOT NULL,
        PostCode NVARCHAR(20) NOT NULL,
        CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE(),
        CONSTRAINT UQ_PostCodeCaches_Address UNIQUE (Address)
    );
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ActionLogs_ClientId')
BEGIN
    CREATE INDEX IX_ActionLogs_ClientId ON ActionLogs(ClientId);
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ActionLogs_CreatedAt')
BEGIN
    CREATE INDEX IX_ActionLogs_CreatedAt ON ActionLogs(CreatedAt DESC);
END
GO

PRINT 'Database schema created successfully.';
