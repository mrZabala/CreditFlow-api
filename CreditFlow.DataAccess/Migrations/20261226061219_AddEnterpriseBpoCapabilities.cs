using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CreditFlow.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddEnterpriseBpoCapabilities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CallDurationSeconds",
                schema: "collections",
                table: "PortfolioAccountActions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExternalCallId",
                schema: "collections",
                table: "PortfolioAccountActions",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RecordingUrl",
                schema: "collections",
                table: "PortfolioAccountActions",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LegalContactEndHour",
                schema: "portfolios",
                table: "Banks",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "LegalContactStartHour",
                schema: "portfolios",
                table: "Banks",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "MaxDailyContactsPerClient",
                schema: "portfolios",
                table: "Banks",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "CommissionRules",
                schema: "collections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    MinDaysPastDue = table.Column<int>(type: "int", nullable: false),
                    MaxDaysPastDue = table.Column<int>(type: "int", nullable: false),
                    RecoveryCommissionPercentage = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    CardActivationBonus = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false, defaultValue: "DOP"),
                    CreationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    ModificationDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreateBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommissionRules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CommissionRules_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DebtorPortalTokens",
                schema: "collections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    Token = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    PortfolioAccountId = table.Column<int>(type: "int", nullable: false),
                    ClientId = table.Column<int>(type: "int", nullable: true),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsUsed = table.Column<bool>(type: "bit", nullable: false),
                    UsedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedByUserId = table.Column<int>(type: "int", nullable: false),
                    CreationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    ModificationDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreateBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DebtorPortalTokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DebtorPortalTokens_Clients_ClientId",
                        column: x => x.ClientId,
                        principalSchema: "crm",
                        principalTable: "Clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DebtorPortalTokens_PortfolioAccounts_PortfolioAccountId",
                        column: x => x.PortfolioAccountId,
                        principalSchema: "portfolios",
                        principalTable: "PortfolioAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DebtorPortalTokens_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DebtorPortalTokens_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "QaEvaluations",
                schema: "collections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    PortfolioAccountActionId = table.Column<int>(type: "int", nullable: false),
                    AgentUserId = table.Column<int>(type: "int", nullable: false),
                    EvaluatorUserId = table.Column<int>(type: "int", nullable: false),
                    GreetingScore = table.Column<int>(type: "int", nullable: false),
                    VerificationScore = table.Column<int>(type: "int", nullable: false),
                    ObjectionHandlingScore = table.Column<int>(type: "int", nullable: false),
                    DispositionAccuracyScore = table.Column<int>(type: "int", nullable: false),
                    TotalScore = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    Passed = table.Column<bool>(type: "bit", nullable: false),
                    Feedback = table.Column<string>(type: "nvarchar(1500)", maxLength: 1500, nullable: true),
                    EvaluatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    ModificationDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreateBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QaEvaluations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QaEvaluations_PortfolioAccountActions_PortfolioAccountActionId",
                        column: x => x.PortfolioAccountActionId,
                        principalSchema: "collections",
                        principalTable: "PortfolioAccountActions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_QaEvaluations_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_QaEvaluations_Users_AgentUserId",
                        column: x => x.AgentUserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_QaEvaluations_Users_EvaluatorUserId",
                        column: x => x.EvaluatorUserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CommissionRules_TenantId_MinDaysPastDue_MaxDaysPastDue",
                schema: "collections",
                table: "CommissionRules",
                columns: new[] { "TenantId", "MinDaysPastDue", "MaxDaysPastDue" });

            migrationBuilder.CreateIndex(
                name: "IX_DebtorPortalTokens_ClientId",
                schema: "collections",
                table: "DebtorPortalTokens",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_DebtorPortalTokens_CreatedByUserId",
                schema: "collections",
                table: "DebtorPortalTokens",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_DebtorPortalTokens_PortfolioAccountId",
                schema: "collections",
                table: "DebtorPortalTokens",
                column: "PortfolioAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_DebtorPortalTokens_TenantId_PortfolioAccountId",
                schema: "collections",
                table: "DebtorPortalTokens",
                columns: new[] { "TenantId", "PortfolioAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_DebtorPortalTokens_Token",
                schema: "collections",
                table: "DebtorPortalTokens",
                column: "Token",
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_QaEvaluations_AgentUserId",
                schema: "collections",
                table: "QaEvaluations",
                column: "AgentUserId");

            migrationBuilder.CreateIndex(
                name: "IX_QaEvaluations_EvaluatorUserId",
                schema: "collections",
                table: "QaEvaluations",
                column: "EvaluatorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_QaEvaluations_PortfolioAccountActionId",
                schema: "collections",
                table: "QaEvaluations",
                column: "PortfolioAccountActionId");

            migrationBuilder.CreateIndex(
                name: "IX_QaEvaluations_TenantId_AgentUserId_EvaluatedAt",
                schema: "collections",
                table: "QaEvaluations",
                columns: new[] { "TenantId", "AgentUserId", "EvaluatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CommissionRules",
                schema: "collections");

            migrationBuilder.DropTable(
                name: "DebtorPortalTokens",
                schema: "collections");

            migrationBuilder.DropTable(
                name: "QaEvaluations",
                schema: "collections");

            migrationBuilder.DropColumn(
                name: "CallDurationSeconds",
                schema: "collections",
                table: "PortfolioAccountActions");

            migrationBuilder.DropColumn(
                name: "ExternalCallId",
                schema: "collections",
                table: "PortfolioAccountActions");

            migrationBuilder.DropColumn(
                name: "RecordingUrl",
                schema: "collections",
                table: "PortfolioAccountActions");

            migrationBuilder.DropColumn(
                name: "LegalContactEndHour",
                schema: "portfolios",
                table: "Banks");

            migrationBuilder.DropColumn(
                name: "LegalContactStartHour",
                schema: "portfolios",
                table: "Banks");

            migrationBuilder.DropColumn(
                name: "MaxDailyContactsPerClient",
                schema: "portfolios",
                table: "Banks");
        }
    }
}
