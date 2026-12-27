using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CreditFlow.DataAccess.Migrations
{
    [DbContext(typeof(CreditFlowDbContext))]
    [Migration("20261227062000_AddEnterpriseFeaturesV2")]
    public partial class AddEnterpriseFeaturesV2 : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'security') EXEC('CREATE SCHEMA [security]');
IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'bpo') EXEC('CREATE SCHEMA [bpo]');

IF OBJECT_ID('security.PasswordResetTokens', 'U') IS NULL
BEGIN
    CREATE TABLE [security].[PasswordResetTokens] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [UserId] INT NOT NULL,
        [TokenHash] NVARCHAR(128) NOT NULL,
        [ExpiresAt] DATETIME2 NOT NULL,
        [IsUsed] BIT NOT NULL DEFAULT 0,
        [UsedAt] DATETIME2 NULL,
        [CreationDate] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        [ModificationDate] DATETIME2 NULL,
        [Active] BIT NOT NULL DEFAULT 1,
        [IsDeleted] BIT NOT NULL DEFAULT 0,
        [CreateBy] NVARCHAR(100) NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_PasswordResetTokens_TokenHash] ON [security].[PasswordResetTokens]([TokenHash]);
END

IF OBJECT_ID('bpo.CommissionSettlements', 'U') IS NULL
BEGIN
    CREATE TABLE [bpo].[CommissionSettlements] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [TenantId] INT NOT NULL,
        [PeriodFrom] DATETIME2 NOT NULL,
        [PeriodTo] DATETIME2 NOT NULL,
        [Currency] NVARCHAR(10) NOT NULL DEFAULT 'DOP',
        [AgentCount] INT NOT NULL DEFAULT 0,
        [TotalRecovery] DECIMAL(18,2) NOT NULL DEFAULT 0,
        [TotalCommission] DECIMAL(18,2) NOT NULL DEFAULT 0,
        [TotalCardBonus] DECIMAL(18,2) NOT NULL DEFAULT 0,
        [TotalPayout] DECIMAL(18,2) NOT NULL DEFAULT 0,
        [ClosedByUserId] INT NOT NULL,
        [ClosedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        [SnapshotJson] NVARCHAR(MAX) NOT NULL DEFAULT '[]',
        [Notes] NVARCHAR(500) NULL,
        [CreationDate] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        [ModificationDate] DATETIME2 NULL,
        [Active] BIT NOT NULL DEFAULT 1,
        [IsDeleted] BIT NOT NULL DEFAULT 0,
        [CreateBy] NVARCHAR(100) NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
END

IF OBJECT_ID('bpo.LegalCases', 'U') IS NULL
BEGIN
    CREATE TABLE [bpo].[LegalCases] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [TenantId] INT NOT NULL,
        [PortfolioAccountId] INT NOT NULL,
        [ClientId] INT NOT NULL,
        [CaseNumber] NVARCHAR(80) NOT NULL,
        [AssignedLawyer] NVARCHAR(150) NOT NULL,
        [CourtName] NVARCHAR(200) NULL,
        [Stage] NVARCHAR(40) NOT NULL DEFAULT 'Notice',
        [ClaimedAmount] DECIMAL(18,2) NOT NULL DEFAULT 0,
        [LegalFees] DECIMAL(18,2) NOT NULL DEFAULT 0,
        [OpenedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        [NextHearingAt] DATETIME2 NULL,
        [Notes] NVARCHAR(MAX) NULL,
        [CreationDate] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        [ModificationDate] DATETIME2 NULL,
        [Active] BIT NOT NULL DEFAULT 1,
        [IsDeleted] BIT NOT NULL DEFAULT 0,
        [CreateBy] NVARCHAR(100) NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
END

IF OBJECT_ID('bpo.ReassignmentRules', 'U') IS NULL
BEGIN
    CREATE TABLE [bpo].[ReassignmentRules] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [TenantId] INT NOT NULL,
        [Name] NVARCHAR(150) NOT NULL,
        [StaleDaysThreshold] INT NOT NULL DEFAULT 7,
        [BrokenPromisesThreshold] INT NOT NULL DEFAULT 2,
        [ActionType] NVARCHAR(40) NOT NULL DEFAULT 'ReassignCollector',
        [IsEnabled] BIT NOT NULL DEFAULT 1,
        [Notes] NVARCHAR(500) NULL,
        [CreationDate] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        [ModificationDate] DATETIME2 NULL,
        [Active] BIT NOT NULL DEFAULT 1,
        [IsDeleted] BIT NOT NULL DEFAULT 0,
        [CreateBy] NVARCHAR(100) NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
END
");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF OBJECT_ID('bpo.ReassignmentRules', 'U') IS NOT NULL DROP TABLE [bpo].[ReassignmentRules];
IF OBJECT_ID('bpo.LegalCases', 'U') IS NOT NULL DROP TABLE [bpo].[LegalCases];
IF OBJECT_ID('bpo.CommissionSettlements', 'U') IS NOT NULL DROP TABLE [bpo].[CommissionSettlements];
IF OBJECT_ID('security.PasswordResetTokens', 'U') IS NOT NULL DROP TABLE [security].[PasswordResetTokens];
");
        }
    }
}
