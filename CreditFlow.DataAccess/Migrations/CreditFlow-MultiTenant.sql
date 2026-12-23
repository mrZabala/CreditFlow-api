IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212040509_InitialCreate'
)
BEGIN
    CREATE TABLE [Clients] (
        [Id] int NOT NULL IDENTITY,
        [DocumentNumber] nvarchar(30) NOT NULL,
        [FullName] nvarchar(max) NOT NULL,
        [Phone] nvarchar(max) NOT NULL,
        [Email] nvarchar(max) NOT NULL,
        [Address] nvarchar(max) NOT NULL,
        [MonthlyIncome] decimal(18,2) NOT NULL,
        [CreditLimit] decimal(18,2) NOT NULL,
        [RiskLevel] int NOT NULL,
        [CreationDate] datetime2 NOT NULL,
        [Active] bit NOT NULL,
        [IsDeleted] bit NOT NULL,
        [ModificationDate] datetime2 NULL,
        [CreateBy] nvarchar(max) NOT NULL,
        [ModifiedBy] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_Clients] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212040509_InitialCreate'
)
BEGIN
    CREATE TABLE [LoanProducts] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(max) NOT NULL,
        [DefaultInterestRate] decimal(18,2) NOT NULL,
        [LateFeeRate] decimal(18,2) NOT NULL,
        [MinTermMonths] int NOT NULL,
        [MaxTermMonths] int NOT NULL,
        [CreationDate] datetime2 NOT NULL,
        [Active] bit NOT NULL,
        [IsDeleted] bit NOT NULL,
        [ModificationDate] datetime2 NULL,
        [CreateBy] nvarchar(max) NOT NULL,
        [ModifiedBy] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_LoanProducts] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212040509_InitialCreate'
)
BEGIN
    CREATE TABLE [Roles] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(50) NOT NULL,
        [Description] nvarchar(250) NOT NULL,
        [CreationDate] datetime2 NOT NULL,
        [Active] bit NOT NULL,
        [IsDeleted] bit NOT NULL,
        [ModificationDate] datetime2 NULL,
        [CreateBy] nvarchar(max) NOT NULL,
        [ModifiedBy] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_Roles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212040509_InitialCreate'
)
BEGIN
    CREATE TABLE [Loans] (
        [Id] int NOT NULL IDENTITY,
        [LoanNumber] nvarchar(30) NOT NULL,
        [ClientId] int NOT NULL,
        [LoanProductId] int NOT NULL,
        [PrincipalAmount] decimal(18,2) NOT NULL,
        [InterestRate] decimal(18,2) NOT NULL,
        [LateFeeRate] decimal(18,2) NOT NULL,
        [TermMonths] int NOT NULL,
        [TotalAmount] decimal(18,2) NOT NULL,
        [RemainingBalance] decimal(18,2) NOT NULL,
        [DisbursementDate] datetime2 NOT NULL,
        [FirstPaymentDate] datetime2 NOT NULL,
        [Status] int NOT NULL,
        [CreationDate] datetime2 NOT NULL,
        [Active] bit NOT NULL,
        [IsDeleted] bit NOT NULL,
        [ModificationDate] datetime2 NULL,
        [CreateBy] nvarchar(max) NOT NULL,
        [ModifiedBy] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_Loans] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Loans_Clients_ClientId] FOREIGN KEY ([ClientId]) REFERENCES [Clients] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Loans_LoanProducts_LoanProductId] FOREIGN KEY ([LoanProductId]) REFERENCES [LoanProducts] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212040509_InitialCreate'
)
BEGIN
    CREATE TABLE [Users] (
        [Id] int NOT NULL IDENTITY,
        [FullName] nvarchar(150) NOT NULL,
        [Username] nvarchar(50) NOT NULL,
        [Email] nvarchar(150) NOT NULL,
        [PasswordHash] nvarchar(500) NOT NULL,
        [RoleId] int NOT NULL,
        [LastLoginDate] datetime2 NULL,
        [CreationDate] datetime2 NOT NULL,
        [Active] bit NOT NULL,
        [IsDeleted] bit NOT NULL,
        [ModificationDate] datetime2 NULL,
        [CreateBy] nvarchar(max) NOT NULL,
        [ModifiedBy] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Users_Roles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [Roles] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212040509_InitialCreate'
)
BEGIN
    CREATE TABLE [CollectionActions] (
        [Id] int NOT NULL IDENTITY,
        [LoanId] int NOT NULL,
        [ActionDate] datetime2 NOT NULL,
        [Channel] int NOT NULL,
        [Outcome] int NOT NULL,
        [Notes] nvarchar(1000) NOT NULL,
        [PromiseDate] datetime2 NULL,
        [PromisedAmount] decimal(18,2) NULL,
        [CreationDate] datetime2 NOT NULL,
        [Active] bit NOT NULL,
        [IsDeleted] bit NOT NULL,
        [ModificationDate] datetime2 NULL,
        [CreateBy] nvarchar(max) NOT NULL,
        [ModifiedBy] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_CollectionActions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CollectionActions_Loans_LoanId] FOREIGN KEY ([LoanId]) REFERENCES [Loans] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212040509_InitialCreate'
)
BEGIN
    CREATE TABLE [Installments] (
        [Id] int NOT NULL IDENTITY,
        [LoanId] int NOT NULL,
        [InstallmentNumber] int NOT NULL,
        [DueDate] datetime2 NOT NULL,
        [PrincipalAmount] decimal(18,2) NOT NULL,
        [InterestAmount] decimal(18,2) NOT NULL,
        [LateFeeAmount] decimal(18,2) NOT NULL,
        [TotalDue] decimal(18,2) NOT NULL,
        [AmountPaid] decimal(18,2) NOT NULL,
        [PaidDate] datetime2 NULL,
        [Status] int NOT NULL,
        [CreationDate] datetime2 NOT NULL,
        [Active] bit NOT NULL,
        [IsDeleted] bit NOT NULL,
        [ModificationDate] datetime2 NULL,
        [CreateBy] nvarchar(max) NOT NULL,
        [ModifiedBy] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_Installments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Installments_Loans_LoanId] FOREIGN KEY ([LoanId]) REFERENCES [Loans] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212040509_InitialCreate'
)
BEGIN
    CREATE TABLE [Payments] (
        [Id] int NOT NULL IDENTITY,
        [ReceiptNumber] nvarchar(30) NOT NULL,
        [LoanId] int NOT NULL,
        [PaymentDate] datetime2 NOT NULL,
        [TotalPaid] decimal(18,2) NOT NULL,
        [PaymentMethod] int NOT NULL,
        [ReferenceNumber] nvarchar(100) NOT NULL,
        [CreationDate] datetime2 NOT NULL,
        [Active] bit NOT NULL,
        [IsDeleted] bit NOT NULL,
        [ModificationDate] datetime2 NULL,
        [CreateBy] nvarchar(max) NOT NULL,
        [ModifiedBy] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_Payments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Payments_Loans_LoanId] FOREIGN KEY ([LoanId]) REFERENCES [Loans] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212040509_InitialCreate'
)
BEGIN
    CREATE TABLE [PaymentAllocations] (
        [Id] int NOT NULL IDENTITY,
        [PaymentId] int NOT NULL,
        [InstallmentId] int NOT NULL,
        [AppliedToLateFee] decimal(18,2) NOT NULL,
        [AppliedToInterest] decimal(18,2) NOT NULL,
        [AppliedToPrincipal] decimal(18,2) NOT NULL,
        [CreationDate] datetime2 NOT NULL,
        [Active] bit NOT NULL,
        [IsDeleted] bit NOT NULL,
        [ModificationDate] datetime2 NULL,
        [CreateBy] nvarchar(max) NOT NULL,
        [ModifiedBy] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_PaymentAllocations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PaymentAllocations_Installments_InstallmentId] FOREIGN KEY ([InstallmentId]) REFERENCES [Installments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PaymentAllocations_Payments_PaymentId] FOREIGN KEY ([PaymentId]) REFERENCES [Payments] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212040509_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Clients_DocumentNumber] ON [Clients] ([DocumentNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212040509_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_CollectionActions_LoanId] ON [CollectionActions] ([LoanId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212040509_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Installments_LoanId] ON [Installments] ([LoanId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212040509_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Loans_ClientId] ON [Loans] ([ClientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212040509_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Loans_LoanNumber] ON [Loans] ([LoanNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212040509_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Loans_LoanProductId] ON [Loans] ([LoanProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212040509_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_PaymentAllocations_InstallmentId] ON [PaymentAllocations] ([InstallmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212040509_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_PaymentAllocations_PaymentId] ON [PaymentAllocations] ([PaymentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212040509_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Payments_LoanId] ON [Payments] ([LoanId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212040509_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Payments_ReceiptNumber] ON [Payments] ([ReceiptNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212040509_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Roles_Name] ON [Roles] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212040509_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Users_Email] ON [Users] ([Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212040509_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Users_RoleId] ON [Users] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212040509_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Users_Username] ON [Users] ([Username]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212040509_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261212040509_InitialCreate', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214175434_OrganizeTablesIntoSchemas'
)
BEGIN
    IF SCHEMA_ID(N'crm') IS NULL EXEC(N'CREATE SCHEMA [crm];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214175434_OrganizeTablesIntoSchemas'
)
BEGIN
    IF SCHEMA_ID(N'billing') IS NULL EXEC(N'CREATE SCHEMA [billing];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214175434_OrganizeTablesIntoSchemas'
)
BEGIN
    IF SCHEMA_ID(N'lending') IS NULL EXEC(N'CREATE SCHEMA [lending];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214175434_OrganizeTablesIntoSchemas'
)
BEGIN
    IF SCHEMA_ID(N'auth') IS NULL EXEC(N'CREATE SCHEMA [auth];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214175434_OrganizeTablesIntoSchemas'
)
BEGIN
    ALTER SCHEMA [auth] TRANSFER [Users];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214175434_OrganizeTablesIntoSchemas'
)
BEGIN
    ALTER SCHEMA [auth] TRANSFER [Roles];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214175434_OrganizeTablesIntoSchemas'
)
BEGIN
    ALTER SCHEMA [billing] TRANSFER [Payments];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214175434_OrganizeTablesIntoSchemas'
)
BEGIN
    ALTER SCHEMA [billing] TRANSFER [PaymentAllocations];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214175434_OrganizeTablesIntoSchemas'
)
BEGIN
    ALTER SCHEMA [lending] TRANSFER [Loans];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214175434_OrganizeTablesIntoSchemas'
)
BEGIN
    ALTER SCHEMA [lending] TRANSFER [Installments];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214175434_OrganizeTablesIntoSchemas'
)
BEGIN
    ALTER SCHEMA [billing] TRANSFER [CollectionActions];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214175434_OrganizeTablesIntoSchemas'
)
BEGIN
    ALTER SCHEMA [crm] TRANSFER [Clients];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214175434_OrganizeTablesIntoSchemas'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261214175434_OrganizeTablesIntoSchemas', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215003018_OrganizeTablesIntoSche'
)
BEGIN
    DROP INDEX [IX_Loans_ClientId] ON [lending].[Loans];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215003018_OrganizeTablesIntoSche'
)
BEGIN
    DROP INDEX [IX_Installments_LoanId] ON [lending].[Installments];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215003018_OrganizeTablesIntoSche'
)
BEGIN
    IF SCHEMA_ID(N'notifications') IS NULL EXEC(N'CREATE SCHEMA [notifications];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215003018_OrganizeTablesIntoSche'
)
BEGIN
    IF SCHEMA_ID(N'security') IS NULL EXEC(N'CREATE SCHEMA [security];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215003018_OrganizeTablesIntoSche'
)
BEGIN
    IF SCHEMA_ID(N'configuration') IS NULL EXEC(N'CREATE SCHEMA [configuration];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215003018_OrganizeTablesIntoSche'
)
BEGIN
    ALTER TABLE [billing].[Payments] ADD [IdempotencyKey] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215003018_OrganizeTablesIntoSche'
)
BEGIN
    ALTER TABLE [billing].[Payments] ADD [IsReversed] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215003018_OrganizeTablesIntoSche'
)
BEGIN
    ALTER TABLE [billing].[Payments] ADD [ReversalReason] nvarchar(500) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215003018_OrganizeTablesIntoSche'
)
BEGIN
    ALTER TABLE [billing].[Payments] ADD [ReversedDate] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215003018_OrganizeTablesIntoSche'
)
BEGIN
    ALTER TABLE [lending].[Loans] ADD [AssignedCollectorId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215003018_OrganizeTablesIntoSche'
)
BEGIN
    ALTER TABLE [lending].[Loans] ADD [ParentLoanId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215003018_OrganizeTablesIntoSche'
)
BEGIN
    ALTER TABLE [lending].[Loans] ADD [RowVersion] rowversion NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215003018_OrganizeTablesIntoSche'
)
BEGIN
    ALTER TABLE [lending].[Installments] ADD [RowVersion] rowversion NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215003018_OrganizeTablesIntoSche'
)
BEGIN
    CREATE TABLE [notifications].[NotificationLogs] (
        [Id] int NOT NULL IDENTITY,
        [ClientId] int NOT NULL,
        [LoanId] int NULL,
        [Channel] int NOT NULL,
        [Recipient] nvarchar(250) NOT NULL,
        [Subject] nvarchar(250) NOT NULL,
        [Message] nvarchar(4000) NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [SentAt] datetime2 NULL,
        [ErrorMessage] nvarchar(2000) NULL,
        [CreationDate] datetime2 NOT NULL,
        [Active] bit NOT NULL,
        [IsDeleted] bit NOT NULL,
        [ModificationDate] datetime2 NULL,
        [CreateBy] nvarchar(max) NOT NULL,
        [ModifiedBy] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_NotificationLogs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_NotificationLogs_Clients_ClientId] FOREIGN KEY ([ClientId]) REFERENCES [crm].[Clients] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_NotificationLogs_Loans_LoanId] FOREIGN KEY ([LoanId]) REFERENCES [lending].[Loans] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215003018_OrganizeTablesIntoSche'
)
BEGIN
    CREATE TABLE [security].[RefreshTokens] (
        [Id] int NOT NULL IDENTITY,
        [Token] nvarchar(500) NOT NULL,
        [ExpiresAt] datetime2 NOT NULL,
        [IsRevoked] bit NOT NULL,
        [UserId] int NOT NULL,
        [CreationDate] datetime2 NOT NULL,
        [Active] bit NOT NULL,
        [IsDeleted] bit NOT NULL,
        [ModificationDate] datetime2 NULL,
        [CreateBy] nvarchar(max) NOT NULL,
        [ModifiedBy] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_RefreshTokens] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RefreshTokens_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [auth].[Users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215003018_OrganizeTablesIntoSche'
)
BEGIN
    CREATE TABLE [configuration].[SystemSettings] (
        [Id] int NOT NULL IDENTITY,
        [Key] nvarchar(100) NOT NULL,
        [Value] nvarchar(500) NOT NULL,
        [Description] nvarchar(500) NOT NULL,
        [DataType] nvarchar(30) NOT NULL,
        [CreationDate] datetime2 NOT NULL,
        [Active] bit NOT NULL,
        [IsDeleted] bit NOT NULL,
        [ModificationDate] datetime2 NULL,
        [CreateBy] nvarchar(max) NOT NULL,
        [ModifiedBy] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_SystemSettings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215003018_OrganizeTablesIntoSche'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Payments_IdempotencyKey] ON [billing].[Payments] ([IdempotencyKey]) WHERE [IdempotencyKey] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215003018_OrganizeTablesIntoSche'
)
BEGIN
    CREATE INDEX [IX_Loans_AssignedCollectorId] ON [lending].[Loans] ([AssignedCollectorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215003018_OrganizeTablesIntoSche'
)
BEGIN
    CREATE INDEX [IX_Loans_ClientId_Status] ON [lending].[Loans] ([ClientId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215003018_OrganizeTablesIntoSche'
)
BEGIN
    CREATE INDEX [IX_Loans_ParentLoanId] ON [lending].[Loans] ([ParentLoanId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215003018_OrganizeTablesIntoSche'
)
BEGIN
    CREATE INDEX [IX_Installments_LoanId_Status_DueDate] ON [lending].[Installments] ([LoanId], [Status], [DueDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215003018_OrganizeTablesIntoSche'
)
BEGIN
    CREATE INDEX [IX_NotificationLogs_ClientId_CreationDate] ON [notifications].[NotificationLogs] ([ClientId], [CreationDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215003018_OrganizeTablesIntoSche'
)
BEGIN
    CREATE INDEX [IX_NotificationLogs_LoanId] ON [notifications].[NotificationLogs] ([LoanId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215003018_OrganizeTablesIntoSche'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RefreshTokens_Token] ON [security].[RefreshTokens] ([Token]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215003018_OrganizeTablesIntoSche'
)
BEGIN
    CREATE INDEX [IX_RefreshTokens_UserId] ON [security].[RefreshTokens] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215003018_OrganizeTablesIntoSche'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SystemSettings_Key] ON [configuration].[SystemSettings] ([Key]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215003018_OrganizeTablesIntoSche'
)
BEGIN
    ALTER TABLE [lending].[Loans] ADD CONSTRAINT [FK_Loans_Loans_ParentLoanId] FOREIGN KEY ([ParentLoanId]) REFERENCES [lending].[Loans] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215003018_OrganizeTablesIntoSche'
)
BEGIN
    ALTER TABLE [lending].[Loans] ADD CONSTRAINT [FK_Loans_Users_AssignedCollectorId] FOREIGN KEY ([AssignedCollectorId]) REFERENCES [auth].[Users] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215003018_OrganizeTablesIntoSche'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261215003018_OrganizeTablesIntoSche', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    DROP INDEX [IX_SystemSettings_Key] ON [configuration].[SystemSettings];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    DROP INDEX [IX_Payments_IdempotencyKey] ON [billing].[Payments];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    DROP INDEX [IX_Payments_ReceiptNumber] ON [billing].[Payments];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    DROP INDEX [IX_Loans_LoanNumber] ON [lending].[Loans];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    DROP INDEX [IX_Clients_DocumentNumber] ON [crm].[Clients];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    IF SCHEMA_ID(N'tenancy') IS NULL EXEC(N'CREATE SCHEMA [tenancy];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    ALTER TABLE [auth].[Users] ADD [TenantId] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    ALTER TABLE [configuration].[SystemSettings] ADD [TenantId] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    ALTER TABLE [billing].[Payments] ADD [TenantId] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    ALTER TABLE [billing].[PaymentAllocations] ADD [TenantId] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    ALTER TABLE [notifications].[NotificationLogs] ADD [TenantId] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    ALTER TABLE [lending].[Loans] ADD [TenantId] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[LoanProducts]') AND [c].[name] = N'Name');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [LoanProducts] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [LoanProducts] ALTER COLUMN [Name] nvarchar(150) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    ALTER TABLE [LoanProducts] ADD [TenantId] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    ALTER TABLE [lending].[Installments] ADD [TenantId] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    ALTER TABLE [billing].[CollectionActions] ADD [TenantId] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[crm].[Clients]') AND [c].[name] = N'Email');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [crm].[Clients] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [crm].[Clients] ALTER COLUMN [Email] nvarchar(150) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    ALTER TABLE [crm].[Clients] ADD [TenantId] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    CREATE TABLE [tenancy].[Tenants] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(200) NOT NULL,
        [TaxId] nvarchar(50) NOT NULL,
        [Email] nvarchar(150) NOT NULL,
        [Phone] nvarchar(50) NOT NULL,
        [Address] nvarchar(300) NOT NULL,
        [SubscriptionPlan] nvarchar(30) NOT NULL,
        [MaxUsers] int NOT NULL,
        [IsActive] bit NOT NULL,
        [CreationDate] datetime2 NOT NULL,
        [Active] bit NOT NULL,
        [IsDeleted] bit NOT NULL,
        [ModificationDate] datetime2 NULL,
        [CreateBy] nvarchar(max) NOT NULL,
        [ModifiedBy] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_Tenants] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    CREATE INDEX [IX_Users_TenantId] ON [auth].[Users] ([TenantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_SystemSettings_TenantId_Key] ON [configuration].[SystemSettings] ([TenantId], [Key]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Payments_TenantId_IdempotencyKey] ON [billing].[Payments] ([TenantId], [IdempotencyKey]) WHERE [IdempotencyKey] IS NOT NULL AND [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Payments_TenantId_ReceiptNumber] ON [billing].[Payments] ([TenantId], [ReceiptNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    CREATE INDEX [IX_PaymentAllocations_TenantId] ON [billing].[PaymentAllocations] ([TenantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    CREATE INDEX [IX_NotificationLogs_TenantId] ON [notifications].[NotificationLogs] ([TenantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Loans_TenantId_LoanNumber] ON [lending].[Loans] ([TenantId], [LoanNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_LoanProducts_TenantId_Name] ON [LoanProducts] ([TenantId], [Name]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    CREATE INDEX [IX_Installments_TenantId] ON [lending].[Installments] ([TenantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    CREATE INDEX [IX_CollectionActions_TenantId] ON [billing].[CollectionActions] ([TenantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Clients_TenantId_DocumentNumber] ON [crm].[Clients] ([TenantId], [DocumentNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Clients_TenantId_Email] ON [crm].[Clients] ([TenantId], [Email]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Tenants_TaxId] ON [tenancy].[Tenants] ([TaxId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    ALTER TABLE [crm].[Clients] ADD CONSTRAINT [FK_Clients_Tenants_TenantId] FOREIGN KEY ([TenantId]) REFERENCES [tenancy].[Tenants] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    ALTER TABLE [billing].[CollectionActions] ADD CONSTRAINT [FK_CollectionActions_Tenants_TenantId] FOREIGN KEY ([TenantId]) REFERENCES [tenancy].[Tenants] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    ALTER TABLE [lending].[Installments] ADD CONSTRAINT [FK_Installments_Tenants_TenantId] FOREIGN KEY ([TenantId]) REFERENCES [tenancy].[Tenants] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    ALTER TABLE [LoanProducts] ADD CONSTRAINT [FK_LoanProducts_Tenants_TenantId] FOREIGN KEY ([TenantId]) REFERENCES [tenancy].[Tenants] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    ALTER TABLE [lending].[Loans] ADD CONSTRAINT [FK_Loans_Tenants_TenantId] FOREIGN KEY ([TenantId]) REFERENCES [tenancy].[Tenants] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    ALTER TABLE [notifications].[NotificationLogs] ADD CONSTRAINT [FK_NotificationLogs_Tenants_TenantId] FOREIGN KEY ([TenantId]) REFERENCES [tenancy].[Tenants] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    ALTER TABLE [billing].[PaymentAllocations] ADD CONSTRAINT [FK_PaymentAllocations_Tenants_TenantId] FOREIGN KEY ([TenantId]) REFERENCES [tenancy].[Tenants] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    ALTER TABLE [billing].[Payments] ADD CONSTRAINT [FK_Payments_Tenants_TenantId] FOREIGN KEY ([TenantId]) REFERENCES [tenancy].[Tenants] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    ALTER TABLE [configuration].[SystemSettings] ADD CONSTRAINT [FK_SystemSettings_Tenants_TenantId] FOREIGN KEY ([TenantId]) REFERENCES [tenancy].[Tenants] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    ALTER TABLE [auth].[Users] ADD CONSTRAINT [FK_Users_Tenants_TenantId] FOREIGN KEY ([TenantId]) REFERENCES [tenancy].[Tenants] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215021459_MultiTenantIsolation'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261215021459_MultiTenantIsolation', N'10.0.12');
END;

COMMIT;
GO

