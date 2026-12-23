using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CreditFlow.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddPortfolioPaymentPlansAndPayments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "PaidAmount",
                schema: "portfolios",
                table: "PortfolioAccounts",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "PortfolioPaymentPlans",
                schema: "collections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    PortfolioAccountId = table.Column<int>(type: "int", nullable: false),
                    AgreedTotalAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DownPaymentAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    InstallmentsCount = table.Column<int>(type: "int", nullable: false),
                    Frequency = table.Column<int>(type: "int", nullable: false),
                    FirstDueDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_PortfolioPaymentPlans", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PortfolioPaymentPlans_PortfolioAccounts_PortfolioAccountId",
                        column: x => x.PortfolioAccountId,
                        principalSchema: "portfolios",
                        principalTable: "PortfolioAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PortfolioPaymentPlans_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PortfolioPaymentPlans_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PortfolioAccountPayments",
                schema: "collections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    PortfolioAccountId = table.Column<int>(type: "int", nullable: false),
                    PaymentPlanId = table.Column<int>(type: "int", nullable: true),
                    ReceiptNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    PaymentDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PaymentMethod = table.Column<int>(type: "int", nullable: false),
                    ReferenceNumber = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    IdempotencyKey = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IsReversed = table.Column<bool>(type: "bit", nullable: false),
                    ReversalReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ReversedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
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
                    table.PrimaryKey("PK_PortfolioAccountPayments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PortfolioAccountPayments_PortfolioAccounts_PortfolioAccountId",
                        column: x => x.PortfolioAccountId,
                        principalSchema: "portfolios",
                        principalTable: "PortfolioAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PortfolioAccountPayments_PortfolioPaymentPlans_PaymentPlanId",
                        column: x => x.PaymentPlanId,
                        principalSchema: "collections",
                        principalTable: "PortfolioPaymentPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PortfolioAccountPayments_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PortfolioAccountPayments_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PortfolioPaymentPlanInstallments",
                schema: "collections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    PaymentPlanId = table.Column<int>(type: "int", nullable: false),
                    InstallmentNumber = table.Column<int>(type: "int", nullable: false),
                    DueDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ScheduledAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PaidAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PaidDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CreationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    ModificationDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreateBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PortfolioPaymentPlanInstallments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PortfolioPaymentPlanInstallments_PortfolioPaymentPlans_PaymentPlanId",
                        column: x => x.PaymentPlanId,
                        principalSchema: "collections",
                        principalTable: "PortfolioPaymentPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PortfolioPaymentPlanInstallments_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioAccountPayments_CreatedByUserId",
                schema: "collections",
                table: "PortfolioAccountPayments",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioAccountPayments_PaymentPlanId",
                schema: "collections",
                table: "PortfolioAccountPayments",
                column: "PaymentPlanId");

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioAccountPayments_PortfolioAccountId",
                schema: "collections",
                table: "PortfolioAccountPayments",
                column: "PortfolioAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioAccountPayments_TenantId_IdempotencyKey",
                schema: "collections",
                table: "PortfolioAccountPayments",
                columns: new[] { "TenantId", "IdempotencyKey" },
                unique: true,
                filter: "[IdempotencyKey] IS NOT NULL AND [IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioAccountPayments_TenantId_PortfolioAccountId_PaymentDate",
                schema: "collections",
                table: "PortfolioAccountPayments",
                columns: new[] { "TenantId", "PortfolioAccountId", "PaymentDate" });

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioAccountPayments_TenantId_ReceiptNumber",
                schema: "collections",
                table: "PortfolioAccountPayments",
                columns: new[] { "TenantId", "ReceiptNumber" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioPaymentPlanInstallments_PaymentPlanId",
                schema: "collections",
                table: "PortfolioPaymentPlanInstallments",
                column: "PaymentPlanId");

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioPaymentPlanInstallments_TenantId_DueDate_Status",
                schema: "collections",
                table: "PortfolioPaymentPlanInstallments",
                columns: new[] { "TenantId", "DueDate", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioPaymentPlanInstallments_TenantId_PaymentPlanId_InstallmentNumber",
                schema: "collections",
                table: "PortfolioPaymentPlanInstallments",
                columns: new[] { "TenantId", "PaymentPlanId", "InstallmentNumber" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioPaymentPlans_CreatedByUserId",
                schema: "collections",
                table: "PortfolioPaymentPlans",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioPaymentPlans_PortfolioAccountId",
                schema: "collections",
                table: "PortfolioPaymentPlans",
                column: "PortfolioAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioPaymentPlans_TenantId_PortfolioAccountId_Status",
                schema: "collections",
                table: "PortfolioPaymentPlans",
                columns: new[] { "TenantId", "PortfolioAccountId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PortfolioAccountPayments",
                schema: "collections");

            migrationBuilder.DropTable(
                name: "PortfolioPaymentPlanInstallments",
                schema: "collections");

            migrationBuilder.DropTable(
                name: "PortfolioPaymentPlans",
                schema: "collections");

            migrationBuilder.DropColumn(
                name: "PaidAmount",
                schema: "portfolios",
                table: "PortfolioAccounts");
        }
    }
}
