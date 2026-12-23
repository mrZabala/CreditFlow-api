using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CreditFlow.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class MultiTenantIsolation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SystemSettings_Key",
                schema: "configuration",
                table: "SystemSettings");

            migrationBuilder.DropIndex(
                name: "IX_Payments_IdempotencyKey",
                schema: "billing",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_Payments_ReceiptNumber",
                schema: "billing",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_Loans_LoanNumber",
                schema: "lending",
                table: "Loans");

            migrationBuilder.DropIndex(
                name: "IX_Clients_DocumentNumber",
                schema: "crm",
                table: "Clients");

            migrationBuilder.EnsureSchema(
                name: "tenancy");

            migrationBuilder.AddColumn<int>(
                name: "TenantId",
                schema: "auth",
                table: "Users",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TenantId",
                schema: "configuration",
                table: "SystemSettings",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TenantId",
                schema: "billing",
                table: "Payments",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TenantId",
                schema: "billing",
                table: "PaymentAllocations",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TenantId",
                schema: "notifications",
                table: "NotificationLogs",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TenantId",
                schema: "lending",
                table: "Loans",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "LoanProducts",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<int>(
                name: "TenantId",
                table: "LoanProducts",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TenantId",
                schema: "lending",
                table: "Installments",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TenantId",
                schema: "billing",
                table: "CollectionActions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                schema: "crm",
                table: "Clients",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<int>(
                name: "TenantId",
                schema: "crm",
                table: "Clients",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "Tenants",
                schema: "tenancy",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TaxId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Address = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    SubscriptionPlan = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    MaxUsers = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    ModificationDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreateBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tenants", x => x.Id);
                });

            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM [auth].[Users] WHERE [TenantId] = 0)
   OR EXISTS (SELECT 1 FROM [crm].[Clients] WHERE [TenantId] = 0)
   OR EXISTS (SELECT 1 FROM [dbo].[LoanProducts] WHERE [TenantId] = 0)
   OR EXISTS (SELECT 1 FROM [lending].[Loans] WHERE [TenantId] = 0)
   OR EXISTS (SELECT 1 FROM [lending].[Installments] WHERE [TenantId] = 0)
   OR EXISTS (SELECT 1 FROM [billing].[Payments] WHERE [TenantId] = 0)
   OR EXISTS (SELECT 1 FROM [billing].[PaymentAllocations] WHERE [TenantId] = 0)
   OR EXISTS (SELECT 1 FROM [billing].[CollectionActions] WHERE [TenantId] = 0)
   OR EXISTS (SELECT 1 FROM [configuration].[SystemSettings] WHERE [TenantId] = 0)
   OR EXISTS (SELECT 1 FROM [notifications].[NotificationLogs] WHERE [TenantId] = 0)
BEGIN
    DECLARE @LegacyTenantId INT;
    SELECT @LegacyTenantId = [Id] FROM [tenancy].[Tenants] WHERE [TaxId] = N'LEGACY-CREDITFLOW';
    IF @LegacyTenantId IS NULL
    BEGIN
        INSERT INTO [tenancy].[Tenants]
            ([Name], [TaxId], [Email], [Phone], [Address], [SubscriptionPlan], [MaxUsers], [IsActive], [CreationDate], [Active], [IsDeleted], [ModificationDate], [CreateBy], [ModifiedBy])
        VALUES
            (N'CreditFlow Legacy', N'LEGACY-CREDITFLOW', N'admin@creditflow.local', N'', N'', N'Enterprise', 100, 1, SYSUTCDATETIME(), 1, 0, NULL, N'migration', N'migration');
        SET @LegacyTenantId = CAST(SCOPE_IDENTITY() AS INT);
    END;

    UPDATE [auth].[Users] SET [TenantId] = @LegacyTenantId WHERE [TenantId] = 0;
    UPDATE [crm].[Clients] SET [TenantId] = @LegacyTenantId WHERE [TenantId] = 0;
    UPDATE [dbo].[LoanProducts] SET [TenantId] = @LegacyTenantId WHERE [TenantId] = 0;
    UPDATE [lending].[Loans] SET [TenantId] = @LegacyTenantId WHERE [TenantId] = 0;
    UPDATE [lending].[Installments] SET [TenantId] = @LegacyTenantId WHERE [TenantId] = 0;
    UPDATE [billing].[Payments] SET [TenantId] = @LegacyTenantId WHERE [TenantId] = 0;
    UPDATE [billing].[PaymentAllocations] SET [TenantId] = @LegacyTenantId WHERE [TenantId] = 0;
    UPDATE [billing].[CollectionActions] SET [TenantId] = @LegacyTenantId WHERE [TenantId] = 0;
    UPDATE [configuration].[SystemSettings] SET [TenantId] = @LegacyTenantId WHERE [TenantId] = 0;
    UPDATE [notifications].[NotificationLogs] SET [TenantId] = @LegacyTenantId WHERE [TenantId] = 0;
END;
");

            migrationBuilder.CreateIndex(
                name: "IX_Users_TenantId",
                schema: "auth",
                table: "Users",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_SystemSettings_TenantId_Key",
                schema: "configuration",
                table: "SystemSettings",
                columns: new[] { "TenantId", "Key" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_TenantId_IdempotencyKey",
                schema: "billing",
                table: "Payments",
                columns: new[] { "TenantId", "IdempotencyKey" },
                unique: true,
                filter: "[IdempotencyKey] IS NOT NULL AND [IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_TenantId_ReceiptNumber",
                schema: "billing",
                table: "Payments",
                columns: new[] { "TenantId", "ReceiptNumber" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentAllocations_TenantId",
                schema: "billing",
                table: "PaymentAllocations",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationLogs_TenantId",
                schema: "notifications",
                table: "NotificationLogs",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Loans_TenantId_LoanNumber",
                schema: "lending",
                table: "Loans",
                columns: new[] { "TenantId", "LoanNumber" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_LoanProducts_TenantId_Name",
                table: "LoanProducts",
                columns: new[] { "TenantId", "Name" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Installments_TenantId",
                schema: "lending",
                table: "Installments",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_CollectionActions_TenantId",
                schema: "billing",
                table: "CollectionActions",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Clients_TenantId_DocumentNumber",
                schema: "crm",
                table: "Clients",
                columns: new[] { "TenantId", "DocumentNumber" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Clients_TenantId_Email",
                schema: "crm",
                table: "Clients",
                columns: new[] { "TenantId", "Email" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Tenants_TaxId",
                schema: "tenancy",
                table: "Tenants",
                column: "TaxId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Clients_Tenants_TenantId",
                schema: "crm",
                table: "Clients",
                column: "TenantId",
                principalSchema: "tenancy",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CollectionActions_Tenants_TenantId",
                schema: "billing",
                table: "CollectionActions",
                column: "TenantId",
                principalSchema: "tenancy",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Installments_Tenants_TenantId",
                schema: "lending",
                table: "Installments",
                column: "TenantId",
                principalSchema: "tenancy",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LoanProducts_Tenants_TenantId",
                table: "LoanProducts",
                column: "TenantId",
                principalSchema: "tenancy",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Loans_Tenants_TenantId",
                schema: "lending",
                table: "Loans",
                column: "TenantId",
                principalSchema: "tenancy",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_NotificationLogs_Tenants_TenantId",
                schema: "notifications",
                table: "NotificationLogs",
                column: "TenantId",
                principalSchema: "tenancy",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PaymentAllocations_Tenants_TenantId",
                schema: "billing",
                table: "PaymentAllocations",
                column: "TenantId",
                principalSchema: "tenancy",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Payments_Tenants_TenantId",
                schema: "billing",
                table: "Payments",
                column: "TenantId",
                principalSchema: "tenancy",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SystemSettings_Tenants_TenantId",
                schema: "configuration",
                table: "SystemSettings",
                column: "TenantId",
                principalSchema: "tenancy",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Tenants_TenantId",
                schema: "auth",
                table: "Users",
                column: "TenantId",
                principalSchema: "tenancy",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Clients_Tenants_TenantId",
                schema: "crm",
                table: "Clients");

            migrationBuilder.DropForeignKey(
                name: "FK_CollectionActions_Tenants_TenantId",
                schema: "billing",
                table: "CollectionActions");

            migrationBuilder.DropForeignKey(
                name: "FK_Installments_Tenants_TenantId",
                schema: "lending",
                table: "Installments");

            migrationBuilder.DropForeignKey(
                name: "FK_LoanProducts_Tenants_TenantId",
                table: "LoanProducts");

            migrationBuilder.DropForeignKey(
                name: "FK_Loans_Tenants_TenantId",
                schema: "lending",
                table: "Loans");

            migrationBuilder.DropForeignKey(
                name: "FK_NotificationLogs_Tenants_TenantId",
                schema: "notifications",
                table: "NotificationLogs");

            migrationBuilder.DropForeignKey(
                name: "FK_PaymentAllocations_Tenants_TenantId",
                schema: "billing",
                table: "PaymentAllocations");

            migrationBuilder.DropForeignKey(
                name: "FK_Payments_Tenants_TenantId",
                schema: "billing",
                table: "Payments");

            migrationBuilder.DropForeignKey(
                name: "FK_SystemSettings_Tenants_TenantId",
                schema: "configuration",
                table: "SystemSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_Users_Tenants_TenantId",
                schema: "auth",
                table: "Users");

            migrationBuilder.DropTable(
                name: "Tenants",
                schema: "tenancy");

            migrationBuilder.DropIndex(
                name: "IX_Users_TenantId",
                schema: "auth",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_SystemSettings_TenantId_Key",
                schema: "configuration",
                table: "SystemSettings");

            migrationBuilder.DropIndex(
                name: "IX_Payments_TenantId_IdempotencyKey",
                schema: "billing",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_Payments_TenantId_ReceiptNumber",
                schema: "billing",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_PaymentAllocations_TenantId",
                schema: "billing",
                table: "PaymentAllocations");

            migrationBuilder.DropIndex(
                name: "IX_NotificationLogs_TenantId",
                schema: "notifications",
                table: "NotificationLogs");

            migrationBuilder.DropIndex(
                name: "IX_Loans_TenantId_LoanNumber",
                schema: "lending",
                table: "Loans");

            migrationBuilder.DropIndex(
                name: "IX_LoanProducts_TenantId_Name",
                table: "LoanProducts");

            migrationBuilder.DropIndex(
                name: "IX_Installments_TenantId",
                schema: "lending",
                table: "Installments");

            migrationBuilder.DropIndex(
                name: "IX_CollectionActions_TenantId",
                schema: "billing",
                table: "CollectionActions");

            migrationBuilder.DropIndex(
                name: "IX_Clients_TenantId_DocumentNumber",
                schema: "crm",
                table: "Clients");

            migrationBuilder.DropIndex(
                name: "IX_Clients_TenantId_Email",
                schema: "crm",
                table: "Clients");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "auth",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "configuration",
                table: "SystemSettings");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "billing",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "billing",
                table: "PaymentAllocations");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "notifications",
                table: "NotificationLogs");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "lending",
                table: "Loans");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "LoanProducts");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "lending",
                table: "Installments");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "billing",
                table: "CollectionActions");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "crm",
                table: "Clients");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "LoanProducts",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150);

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                schema: "crm",
                table: "Clients",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150);

            migrationBuilder.CreateIndex(
                name: "IX_SystemSettings_Key",
                schema: "configuration",
                table: "SystemSettings",
                column: "Key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Payments_IdempotencyKey",
                schema: "billing",
                table: "Payments",
                column: "IdempotencyKey",
                unique: true,
                filter: "[IdempotencyKey] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_ReceiptNumber",
                schema: "billing",
                table: "Payments",
                column: "ReceiptNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Loans_LoanNumber",
                schema: "lending",
                table: "Loans",
                column: "LoanNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Clients_DocumentNumber",
                schema: "crm",
                table: "Clients",
                column: "DocumentNumber",
                unique: true);
        }
    }
}
