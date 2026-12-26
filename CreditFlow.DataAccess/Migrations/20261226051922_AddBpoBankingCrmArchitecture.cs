using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CreditFlow.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddBpoBankingCrmArchitecture : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "cards");

            migrationBuilder.AddColumn<int>(
                name: "AgentSpecialty",
                schema: "auth",
                table: "Users",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "LiveStatus",
                schema: "auth",
                table: "Users",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "LiveStatusUpdatedAt",
                schema: "auth",
                table: "Users",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BankId",
                schema: "portfolios",
                table: "PortfolioBatches",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CreatedRecords",
                schema: "portfolios",
                table: "PortfolioBatches",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "ErrorLogsJson",
                schema: "portfolios",
                table: "PortfolioBatches",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SkippedDuplicates",
                schema: "portfolios",
                table: "PortfolioBatches",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "UpdatedRecords",
                schema: "portfolios",
                table: "PortfolioBatches",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "EntityId",
                schema: "collections",
                table: "PortfolioAuditLogs",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EntityType",
                schema: "collections",
                table: "PortfolioAuditLogs",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: false,
                defaultValue: "PortfolioAccount");

            migrationBuilder.AddColumn<int>(
                name: "PerformedByUserId",
                schema: "collections",
                table: "PortfolioAuditLogs",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BankId",
                schema: "portfolios",
                table: "PortfolioAccounts",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LastDispositionId",
                schema: "portfolios",
                table: "PortfolioAccounts",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "NextCallbackDate",
                schema: "portfolios",
                table: "PortfolioAccounts",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ApprovedAt",
                schema: "collections",
                table: "PortfolioAccountPayments",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ApprovedByUserId",
                schema: "collections",
                table: "PortfolioAccountPayments",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReconciledBatchId",
                schema: "collections",
                table: "PortfolioAccountPayments",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReconciliationStatus",
                schema: "collections",
                table: "PortfolioAccountPayments",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "RejectionReason",
                schema: "collections",
                table: "PortfolioAccountPayments",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CallbackScheduledAt",
                schema: "collections",
                table: "PortfolioAccountActions",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CardLeadId",
                schema: "collections",
                table: "PortfolioAccountActions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DispositionCategoryId",
                schema: "collections",
                table: "PortfolioAccountActions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DispositionId",
                schema: "collections",
                table: "PortfolioAccountActions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PeriodType",
                schema: "collections",
                table: "CollectorGoals",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TargetCardsActivated",
                schema: "collections",
                table: "CollectorGoals",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "ExternalBankClientId",
                schema: "crm",
                table: "Clients",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "HasPreapprovedCard",
                schema: "crm",
                table: "Clients",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "PreapprovedCardCatalogId",
                schema: "crm",
                table: "Clients",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PreapprovedCardName",
                schema: "crm",
                table: "Clients",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PreapprovedLimit",
                schema: "crm",
                table: "Clients",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastStatusChangeAt",
                schema: "workforce",
                table: "AttendanceLogs",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LiveStatus",
                schema: "workforce",
                table: "AttendanceLogs",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "Banks",
                schema: "portfolios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ContactName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    ContactEmail = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ContactPhone = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    DefaultCurrency = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false, defaultValue: "DOP"),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    ModificationDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreateBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Banks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Banks_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ClientPhones",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    ClientId = table.Column<int>(type: "int", nullable: false),
                    PhoneNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    IsPrimary = table.Column<bool>(type: "bit", nullable: false),
                    IsWhatsAppEnabled = table.Column<bool>(type: "bit", nullable: false),
                    IsVerified = table.Column<bool>(type: "bit", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    ModificationDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreateBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClientPhones", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClientPhones_Clients_ClientId",
                        column: x => x.ClientId,
                        principalSchema: "crm",
                        principalTable: "Clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClientPhones_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ContactTemplates",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Channel = table.Column<int>(type: "int", nullable: false),
                    Scope = table.Column<int>(type: "int", nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Body = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    CreationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    ModificationDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreateBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContactTemplates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ContactTemplates_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DispositionCategories",
                schema: "collections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Scope = table.Column<int>(type: "int", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    CreationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    ModificationDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreateBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DispositionCategories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DispositionCategories_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CardCatalogs",
                schema: "cards",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    BankId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Network = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false, defaultValue: "DOP"),
                    MinLimit = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    MaxLimit = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    AnnualFee = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    InterestRate = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    Requirements = table.Column<string>(type: "nvarchar(1500)", maxLength: 1500, nullable: true),
                    Benefits = table.Column<string>(type: "nvarchar(1500)", maxLength: 1500, nullable: true),
                    CreationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    ModificationDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreateBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CardCatalogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CardCatalogs_Banks_BankId",
                        column: x => x.BankId,
                        principalSchema: "portfolios",
                        principalTable: "Banks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CardCatalogs_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Dispositions",
                schema: "collections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IsEffectiveContact = table.Column<bool>(type: "bit", nullable: false),
                    RequiresCallbackDate = table.Column<bool>(type: "bit", nullable: false),
                    RequiresPromiseAmountAndDate = table.Column<bool>(type: "bit", nullable: false),
                    SuggestedAccountStatus = table.Column<int>(type: "int", nullable: true),
                    SuggestedLeadStage = table.Column<int>(type: "int", nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    CreationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    ModificationDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreateBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Dispositions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Dispositions_DispositionCategories_CategoryId",
                        column: x => x.CategoryId,
                        principalSchema: "collections",
                        principalTable: "DispositionCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Dispositions_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CardLeads",
                schema: "cards",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    ClientId = table.Column<int>(type: "int", nullable: false),
                    BankId = table.Column<int>(type: "int", nullable: true),
                    CardCatalogId = table.Column<int>(type: "int", nullable: true),
                    PortfolioBatchId = table.Column<int>(type: "int", nullable: true),
                    AssignedAgentId = table.Column<int>(type: "int", nullable: true),
                    AssignedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Stage = table.Column<int>(type: "int", nullable: false),
                    PreapprovedLimit = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    ApprovedLimit = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Source = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    NextCallbackAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastInteractionAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ClosedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RejectionReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1500)", maxLength: 1500, nullable: true),
                    IsValidatedBySupervisor = table.Column<bool>(type: "bit", nullable: false),
                    ValidatedByUserId = table.Column<int>(type: "int", nullable: true),
                    ValidatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    ModificationDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreateBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CardLeads", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CardLeads_Banks_BankId",
                        column: x => x.BankId,
                        principalSchema: "portfolios",
                        principalTable: "Banks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CardLeads_CardCatalogs_CardCatalogId",
                        column: x => x.CardCatalogId,
                        principalSchema: "cards",
                        principalTable: "CardCatalogs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CardLeads_Clients_ClientId",
                        column: x => x.ClientId,
                        principalSchema: "crm",
                        principalTable: "Clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CardLeads_PortfolioBatches_PortfolioBatchId",
                        column: x => x.PortfolioBatchId,
                        principalSchema: "portfolios",
                        principalTable: "PortfolioBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CardLeads_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CardLeads_Users_AssignedAgentId",
                        column: x => x.AssignedAgentId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CardLeads_Users_ValidatedByUserId",
                        column: x => x.ValidatedByUserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioBatches_BankId",
                schema: "portfolios",
                table: "PortfolioBatches",
                column: "BankId");

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioBatches_TenantId_BankId",
                schema: "portfolios",
                table: "PortfolioBatches",
                columns: new[] { "TenantId", "BankId" });

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioAuditLogs_PerformedByUserId",
                schema: "collections",
                table: "PortfolioAuditLogs",
                column: "PerformedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioAuditLogs_TenantId_EntityType_EntityId",
                schema: "collections",
                table: "PortfolioAuditLogs",
                columns: new[] { "TenantId", "EntityType", "EntityId" });

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioAccounts_BankId",
                schema: "portfolios",
                table: "PortfolioAccounts",
                column: "BankId");

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioAccounts_LastDispositionId",
                schema: "portfolios",
                table: "PortfolioAccounts",
                column: "LastDispositionId");

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioAccounts_TenantId_BankId_ExternalAccountNumber",
                schema: "portfolios",
                table: "PortfolioAccounts",
                columns: new[] { "TenantId", "BankId", "ExternalAccountNumber" },
                unique: true,
                filter: "[BankId] IS NOT NULL AND [IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioAccounts_TenantId_NextCallbackDate",
                schema: "portfolios",
                table: "PortfolioAccounts",
                columns: new[] { "TenantId", "NextCallbackDate" });

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioAccountPayments_ApprovedByUserId",
                schema: "collections",
                table: "PortfolioAccountPayments",
                column: "ApprovedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioAccountPayments_ReconciledBatchId",
                schema: "collections",
                table: "PortfolioAccountPayments",
                column: "ReconciledBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioAccountPayments_TenantId_ReconciliationStatus_PaymentDate",
                schema: "collections",
                table: "PortfolioAccountPayments",
                columns: new[] { "TenantId", "ReconciliationStatus", "PaymentDate" });

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioAccountActions_CardLeadId",
                schema: "collections",
                table: "PortfolioAccountActions",
                column: "CardLeadId");

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioAccountActions_DispositionCategoryId",
                schema: "collections",
                table: "PortfolioAccountActions",
                column: "DispositionCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioAccountActions_DispositionId",
                schema: "collections",
                table: "PortfolioAccountActions",
                column: "DispositionId");

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioAccountActions_TenantId_CallbackScheduledAt",
                schema: "collections",
                table: "PortfolioAccountActions",
                columns: new[] { "TenantId", "CallbackScheduledAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Clients_PreapprovedCardCatalogId",
                schema: "crm",
                table: "Clients",
                column: "PreapprovedCardCatalogId");

            migrationBuilder.CreateIndex(
                name: "IX_Clients_TenantId_ExternalBankClientId",
                schema: "crm",
                table: "Clients",
                columns: new[] { "TenantId", "ExternalBankClientId" },
                unique: true,
                filter: "[ExternalBankClientId] IS NOT NULL AND [IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Clients_TenantId_HasPreapprovedCard",
                schema: "crm",
                table: "Clients",
                columns: new[] { "TenantId", "HasPreapprovedCard" });

            migrationBuilder.CreateIndex(
                name: "IX_Banks_TenantId_Code",
                schema: "portfolios",
                table: "Banks",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Banks_TenantId_Name",
                schema: "portfolios",
                table: "Banks",
                columns: new[] { "TenantId", "Name" });

            migrationBuilder.CreateIndex(
                name: "IX_CardCatalogs_BankId",
                schema: "cards",
                table: "CardCatalogs",
                column: "BankId");

            migrationBuilder.CreateIndex(
                name: "IX_CardCatalogs_TenantId_BankId",
                schema: "cards",
                table: "CardCatalogs",
                columns: new[] { "TenantId", "BankId" });

            migrationBuilder.CreateIndex(
                name: "IX_CardCatalogs_TenantId_Code",
                schema: "cards",
                table: "CardCatalogs",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_CardLeads_AssignedAgentId",
                schema: "cards",
                table: "CardLeads",
                column: "AssignedAgentId");

            migrationBuilder.CreateIndex(
                name: "IX_CardLeads_BankId",
                schema: "cards",
                table: "CardLeads",
                column: "BankId");

            migrationBuilder.CreateIndex(
                name: "IX_CardLeads_CardCatalogId",
                schema: "cards",
                table: "CardLeads",
                column: "CardCatalogId");

            migrationBuilder.CreateIndex(
                name: "IX_CardLeads_ClientId",
                schema: "cards",
                table: "CardLeads",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_CardLeads_PortfolioBatchId",
                schema: "cards",
                table: "CardLeads",
                column: "PortfolioBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_CardLeads_TenantId_AssignedAgentId_Stage",
                schema: "cards",
                table: "CardLeads",
                columns: new[] { "TenantId", "AssignedAgentId", "Stage" });

            migrationBuilder.CreateIndex(
                name: "IX_CardLeads_TenantId_ClientId_Stage",
                schema: "cards",
                table: "CardLeads",
                columns: new[] { "TenantId", "ClientId", "Stage" });

            migrationBuilder.CreateIndex(
                name: "IX_CardLeads_TenantId_NextCallbackAt",
                schema: "cards",
                table: "CardLeads",
                columns: new[] { "TenantId", "NextCallbackAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CardLeads_ValidatedByUserId",
                schema: "cards",
                table: "CardLeads",
                column: "ValidatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ClientPhones_ClientId",
                schema: "crm",
                table: "ClientPhones",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_ClientPhones_TenantId_ClientId_IsPrimary",
                schema: "crm",
                table: "ClientPhones",
                columns: new[] { "TenantId", "ClientId", "IsPrimary" });

            migrationBuilder.CreateIndex(
                name: "IX_ClientPhones_TenantId_PhoneNumber",
                schema: "crm",
                table: "ClientPhones",
                columns: new[] { "TenantId", "PhoneNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_ContactTemplates_TenantId_Channel_Scope",
                schema: "crm",
                table: "ContactTemplates",
                columns: new[] { "TenantId", "Channel", "Scope" });

            migrationBuilder.CreateIndex(
                name: "IX_ContactTemplates_TenantId_Code",
                schema: "crm",
                table: "ContactTemplates",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_DispositionCategories_TenantId_Code",
                schema: "collections",
                table: "DispositionCategories",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_DispositionCategories_TenantId_Scope_SortOrder",
                schema: "collections",
                table: "DispositionCategories",
                columns: new[] { "TenantId", "Scope", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_Dispositions_CategoryId",
                schema: "collections",
                table: "Dispositions",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Dispositions_TenantId_CategoryId_SortOrder",
                schema: "collections",
                table: "Dispositions",
                columns: new[] { "TenantId", "CategoryId", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_Dispositions_TenantId_Code",
                schema: "collections",
                table: "Dispositions",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.AddForeignKey(
                name: "FK_Clients_CardCatalogs_PreapprovedCardCatalogId",
                schema: "crm",
                table: "Clients",
                column: "PreapprovedCardCatalogId",
                principalSchema: "cards",
                principalTable: "CardCatalogs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PortfolioAccountActions_CardLeads_CardLeadId",
                schema: "collections",
                table: "PortfolioAccountActions",
                column: "CardLeadId",
                principalSchema: "cards",
                principalTable: "CardLeads",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PortfolioAccountActions_DispositionCategories_DispositionCategoryId",
                schema: "collections",
                table: "PortfolioAccountActions",
                column: "DispositionCategoryId",
                principalSchema: "collections",
                principalTable: "DispositionCategories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PortfolioAccountActions_Dispositions_DispositionId",
                schema: "collections",
                table: "PortfolioAccountActions",
                column: "DispositionId",
                principalSchema: "collections",
                principalTable: "Dispositions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PortfolioAccountPayments_PortfolioBatches_ReconciledBatchId",
                schema: "collections",
                table: "PortfolioAccountPayments",
                column: "ReconciledBatchId",
                principalSchema: "portfolios",
                principalTable: "PortfolioBatches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PortfolioAccountPayments_Users_ApprovedByUserId",
                schema: "collections",
                table: "PortfolioAccountPayments",
                column: "ApprovedByUserId",
                principalSchema: "auth",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PortfolioAccounts_Banks_BankId",
                schema: "portfolios",
                table: "PortfolioAccounts",
                column: "BankId",
                principalSchema: "portfolios",
                principalTable: "Banks",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PortfolioAccounts_Dispositions_LastDispositionId",
                schema: "portfolios",
                table: "PortfolioAccounts",
                column: "LastDispositionId",
                principalSchema: "collections",
                principalTable: "Dispositions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PortfolioAuditLogs_Users_PerformedByUserId",
                schema: "collections",
                table: "PortfolioAuditLogs",
                column: "PerformedByUserId",
                principalSchema: "auth",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PortfolioBatches_Banks_BankId",
                schema: "portfolios",
                table: "PortfolioBatches",
                column: "BankId",
                principalSchema: "portfolios",
                principalTable: "Banks",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Clients_CardCatalogs_PreapprovedCardCatalogId",
                schema: "crm",
                table: "Clients");

            migrationBuilder.DropForeignKey(
                name: "FK_PortfolioAccountActions_CardLeads_CardLeadId",
                schema: "collections",
                table: "PortfolioAccountActions");

            migrationBuilder.DropForeignKey(
                name: "FK_PortfolioAccountActions_DispositionCategories_DispositionCategoryId",
                schema: "collections",
                table: "PortfolioAccountActions");

            migrationBuilder.DropForeignKey(
                name: "FK_PortfolioAccountActions_Dispositions_DispositionId",
                schema: "collections",
                table: "PortfolioAccountActions");

            migrationBuilder.DropForeignKey(
                name: "FK_PortfolioAccountPayments_PortfolioBatches_ReconciledBatchId",
                schema: "collections",
                table: "PortfolioAccountPayments");

            migrationBuilder.DropForeignKey(
                name: "FK_PortfolioAccountPayments_Users_ApprovedByUserId",
                schema: "collections",
                table: "PortfolioAccountPayments");

            migrationBuilder.DropForeignKey(
                name: "FK_PortfolioAccounts_Banks_BankId",
                schema: "portfolios",
                table: "PortfolioAccounts");

            migrationBuilder.DropForeignKey(
                name: "FK_PortfolioAccounts_Dispositions_LastDispositionId",
                schema: "portfolios",
                table: "PortfolioAccounts");

            migrationBuilder.DropForeignKey(
                name: "FK_PortfolioAuditLogs_Users_PerformedByUserId",
                schema: "collections",
                table: "PortfolioAuditLogs");

            migrationBuilder.DropForeignKey(
                name: "FK_PortfolioBatches_Banks_BankId",
                schema: "portfolios",
                table: "PortfolioBatches");

            migrationBuilder.DropTable(
                name: "CardLeads",
                schema: "cards");

            migrationBuilder.DropTable(
                name: "ClientPhones",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "ContactTemplates",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "Dispositions",
                schema: "collections");

            migrationBuilder.DropTable(
                name: "CardCatalogs",
                schema: "cards");

            migrationBuilder.DropTable(
                name: "DispositionCategories",
                schema: "collections");

            migrationBuilder.DropTable(
                name: "Banks",
                schema: "portfolios");

            migrationBuilder.DropIndex(
                name: "IX_PortfolioBatches_BankId",
                schema: "portfolios",
                table: "PortfolioBatches");

            migrationBuilder.DropIndex(
                name: "IX_PortfolioBatches_TenantId_BankId",
                schema: "portfolios",
                table: "PortfolioBatches");

            migrationBuilder.DropIndex(
                name: "IX_PortfolioAuditLogs_PerformedByUserId",
                schema: "collections",
                table: "PortfolioAuditLogs");

            migrationBuilder.DropIndex(
                name: "IX_PortfolioAuditLogs_TenantId_EntityType_EntityId",
                schema: "collections",
                table: "PortfolioAuditLogs");

            migrationBuilder.DropIndex(
                name: "IX_PortfolioAccounts_BankId",
                schema: "portfolios",
                table: "PortfolioAccounts");

            migrationBuilder.DropIndex(
                name: "IX_PortfolioAccounts_LastDispositionId",
                schema: "portfolios",
                table: "PortfolioAccounts");

            migrationBuilder.DropIndex(
                name: "IX_PortfolioAccounts_TenantId_BankId_ExternalAccountNumber",
                schema: "portfolios",
                table: "PortfolioAccounts");

            migrationBuilder.DropIndex(
                name: "IX_PortfolioAccounts_TenantId_NextCallbackDate",
                schema: "portfolios",
                table: "PortfolioAccounts");

            migrationBuilder.DropIndex(
                name: "IX_PortfolioAccountPayments_ApprovedByUserId",
                schema: "collections",
                table: "PortfolioAccountPayments");

            migrationBuilder.DropIndex(
                name: "IX_PortfolioAccountPayments_ReconciledBatchId",
                schema: "collections",
                table: "PortfolioAccountPayments");

            migrationBuilder.DropIndex(
                name: "IX_PortfolioAccountPayments_TenantId_ReconciliationStatus_PaymentDate",
                schema: "collections",
                table: "PortfolioAccountPayments");

            migrationBuilder.DropIndex(
                name: "IX_PortfolioAccountActions_CardLeadId",
                schema: "collections",
                table: "PortfolioAccountActions");

            migrationBuilder.DropIndex(
                name: "IX_PortfolioAccountActions_DispositionCategoryId",
                schema: "collections",
                table: "PortfolioAccountActions");

            migrationBuilder.DropIndex(
                name: "IX_PortfolioAccountActions_DispositionId",
                schema: "collections",
                table: "PortfolioAccountActions");

            migrationBuilder.DropIndex(
                name: "IX_PortfolioAccountActions_TenantId_CallbackScheduledAt",
                schema: "collections",
                table: "PortfolioAccountActions");

            migrationBuilder.DropIndex(
                name: "IX_Clients_PreapprovedCardCatalogId",
                schema: "crm",
                table: "Clients");

            migrationBuilder.DropIndex(
                name: "IX_Clients_TenantId_ExternalBankClientId",
                schema: "crm",
                table: "Clients");

            migrationBuilder.DropIndex(
                name: "IX_Clients_TenantId_HasPreapprovedCard",
                schema: "crm",
                table: "Clients");

            migrationBuilder.DropColumn(
                name: "AgentSpecialty",
                schema: "auth",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "LiveStatus",
                schema: "auth",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "LiveStatusUpdatedAt",
                schema: "auth",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "BankId",
                schema: "portfolios",
                table: "PortfolioBatches");

            migrationBuilder.DropColumn(
                name: "CreatedRecords",
                schema: "portfolios",
                table: "PortfolioBatches");

            migrationBuilder.DropColumn(
                name: "ErrorLogsJson",
                schema: "portfolios",
                table: "PortfolioBatches");

            migrationBuilder.DropColumn(
                name: "SkippedDuplicates",
                schema: "portfolios",
                table: "PortfolioBatches");

            migrationBuilder.DropColumn(
                name: "UpdatedRecords",
                schema: "portfolios",
                table: "PortfolioBatches");

            migrationBuilder.DropColumn(
                name: "EntityId",
                schema: "collections",
                table: "PortfolioAuditLogs");

            migrationBuilder.DropColumn(
                name: "EntityType",
                schema: "collections",
                table: "PortfolioAuditLogs");

            migrationBuilder.DropColumn(
                name: "PerformedByUserId",
                schema: "collections",
                table: "PortfolioAuditLogs");

            migrationBuilder.DropColumn(
                name: "BankId",
                schema: "portfolios",
                table: "PortfolioAccounts");

            migrationBuilder.DropColumn(
                name: "LastDispositionId",
                schema: "portfolios",
                table: "PortfolioAccounts");

            migrationBuilder.DropColumn(
                name: "NextCallbackDate",
                schema: "portfolios",
                table: "PortfolioAccounts");

            migrationBuilder.DropColumn(
                name: "ApprovedAt",
                schema: "collections",
                table: "PortfolioAccountPayments");

            migrationBuilder.DropColumn(
                name: "ApprovedByUserId",
                schema: "collections",
                table: "PortfolioAccountPayments");

            migrationBuilder.DropColumn(
                name: "ReconciledBatchId",
                schema: "collections",
                table: "PortfolioAccountPayments");

            migrationBuilder.DropColumn(
                name: "ReconciliationStatus",
                schema: "collections",
                table: "PortfolioAccountPayments");

            migrationBuilder.DropColumn(
                name: "RejectionReason",
                schema: "collections",
                table: "PortfolioAccountPayments");

            migrationBuilder.DropColumn(
                name: "CallbackScheduledAt",
                schema: "collections",
                table: "PortfolioAccountActions");

            migrationBuilder.DropColumn(
                name: "CardLeadId",
                schema: "collections",
                table: "PortfolioAccountActions");

            migrationBuilder.DropColumn(
                name: "DispositionCategoryId",
                schema: "collections",
                table: "PortfolioAccountActions");

            migrationBuilder.DropColumn(
                name: "DispositionId",
                schema: "collections",
                table: "PortfolioAccountActions");

            migrationBuilder.DropColumn(
                name: "PeriodType",
                schema: "collections",
                table: "CollectorGoals");

            migrationBuilder.DropColumn(
                name: "TargetCardsActivated",
                schema: "collections",
                table: "CollectorGoals");

            migrationBuilder.DropColumn(
                name: "ExternalBankClientId",
                schema: "crm",
                table: "Clients");

            migrationBuilder.DropColumn(
                name: "HasPreapprovedCard",
                schema: "crm",
                table: "Clients");

            migrationBuilder.DropColumn(
                name: "PreapprovedCardCatalogId",
                schema: "crm",
                table: "Clients");

            migrationBuilder.DropColumn(
                name: "PreapprovedCardName",
                schema: "crm",
                table: "Clients");

            migrationBuilder.DropColumn(
                name: "PreapprovedLimit",
                schema: "crm",
                table: "Clients");

            migrationBuilder.DropColumn(
                name: "LastStatusChangeAt",
                schema: "workforce",
                table: "AttendanceLogs");

            migrationBuilder.DropColumn(
                name: "LiveStatus",
                schema: "workforce",
                table: "AttendanceLogs");
        }
    }
}
