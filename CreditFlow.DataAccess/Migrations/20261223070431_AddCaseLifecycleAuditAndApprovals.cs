using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CreditFlow.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddCaseLifecycleAuditAndApprovals : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ApprovedAt",
                schema: "collections",
                table: "PortfolioPaymentPlans",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApprovedBy",
                schema: "collections",
                table: "PortfolioPaymentPlans",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DiscountAmount",
                schema: "collections",
                table: "PortfolioPaymentPlans",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "DiscountPercentage",
                schema: "collections",
                table: "PortfolioPaymentPlans",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "RejectionReason",
                schema: "collections",
                table: "PortfolioPaymentPlans",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LifecycleStatus",
                schema: "portfolios",
                table: "PortfolioAccounts",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "ReopenReason",
                schema: "portfolios",
                table: "PortfolioAccounts",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReopenedAt",
                schema: "portfolios",
                table: "PortfolioAccounts",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReopenedBy",
                schema: "portfolios",
                table: "PortfolioAccounts",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReturnedAt",
                schema: "portfolios",
                table: "PortfolioAccounts",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReturnedReason",
                schema: "portfolios",
                table: "PortfolioAccounts",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EvidenceContentType",
                schema: "collections",
                table: "PortfolioAccountPayments",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EvidenceDataBase64",
                schema: "collections",
                table: "PortfolioAccountPayments",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EvidenceFileName",
                schema: "collections",
                table: "PortfolioAccountPayments",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PortfolioAuditLogs",
                schema: "collections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    PortfolioAccountId = table.Column<int>(type: "int", nullable: true),
                    ActionType = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    PreviousValue = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    NewValue = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    PerformedBy = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    PerformedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    ModificationDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreateBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PortfolioAuditLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PortfolioAuditLogs_PortfolioAccounts_PortfolioAccountId",
                        column: x => x.PortfolioAccountId,
                        principalSchema: "portfolios",
                        principalTable: "PortfolioAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PortfolioAuditLogs_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioAuditLogs_PortfolioAccountId",
                schema: "collections",
                table: "PortfolioAuditLogs",
                column: "PortfolioAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioAuditLogs_TenantId_PerformedAt",
                schema: "collections",
                table: "PortfolioAuditLogs",
                columns: new[] { "TenantId", "PerformedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioAuditLogs_TenantId_PortfolioAccountId",
                schema: "collections",
                table: "PortfolioAuditLogs",
                columns: new[] { "TenantId", "PortfolioAccountId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PortfolioAuditLogs",
                schema: "collections");

            migrationBuilder.DropColumn(
                name: "ApprovedAt",
                schema: "collections",
                table: "PortfolioPaymentPlans");

            migrationBuilder.DropColumn(
                name: "ApprovedBy",
                schema: "collections",
                table: "PortfolioPaymentPlans");

            migrationBuilder.DropColumn(
                name: "DiscountAmount",
                schema: "collections",
                table: "PortfolioPaymentPlans");

            migrationBuilder.DropColumn(
                name: "DiscountPercentage",
                schema: "collections",
                table: "PortfolioPaymentPlans");

            migrationBuilder.DropColumn(
                name: "RejectionReason",
                schema: "collections",
                table: "PortfolioPaymentPlans");

            migrationBuilder.DropColumn(
                name: "LifecycleStatus",
                schema: "portfolios",
                table: "PortfolioAccounts");

            migrationBuilder.DropColumn(
                name: "ReopenReason",
                schema: "portfolios",
                table: "PortfolioAccounts");

            migrationBuilder.DropColumn(
                name: "ReopenedAt",
                schema: "portfolios",
                table: "PortfolioAccounts");

            migrationBuilder.DropColumn(
                name: "ReopenedBy",
                schema: "portfolios",
                table: "PortfolioAccounts");

            migrationBuilder.DropColumn(
                name: "ReturnedAt",
                schema: "portfolios",
                table: "PortfolioAccounts");

            migrationBuilder.DropColumn(
                name: "ReturnedReason",
                schema: "portfolios",
                table: "PortfolioAccounts");

            migrationBuilder.DropColumn(
                name: "EvidenceContentType",
                schema: "collections",
                table: "PortfolioAccountPayments");

            migrationBuilder.DropColumn(
                name: "EvidenceDataBase64",
                schema: "collections",
                table: "PortfolioAccountPayments");

            migrationBuilder.DropColumn(
                name: "EvidenceFileName",
                schema: "collections",
                table: "PortfolioAccountPayments");
        }
    }
}
