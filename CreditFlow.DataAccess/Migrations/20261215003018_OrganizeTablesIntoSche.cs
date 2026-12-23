using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CreditFlow.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class OrganizeTablesIntoSche : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Loans_ClientId",
                schema: "lending",
                table: "Loans");

            migrationBuilder.DropIndex(
                name: "IX_Installments_LoanId",
                schema: "lending",
                table: "Installments");

            migrationBuilder.EnsureSchema(
                name: "notifications");

            migrationBuilder.EnsureSchema(
                name: "security");

            migrationBuilder.EnsureSchema(
                name: "configuration");

            migrationBuilder.AddColumn<string>(
                name: "IdempotencyKey",
                schema: "billing",
                table: "Payments",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsReversed",
                schema: "billing",
                table: "Payments",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ReversalReason",
                schema: "billing",
                table: "Payments",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReversedDate",
                schema: "billing",
                table: "Payments",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AssignedCollectorId",
                schema: "lending",
                table: "Loans",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ParentLoanId",
                schema: "lending",
                table: "Loans",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                schema: "lending",
                table: "Loans",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                schema: "lending",
                table: "Installments",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.CreateTable(
                name: "NotificationLogs",
                schema: "notifications",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClientId = table.Column<int>(type: "int", nullable: false),
                    LoanId = table.Column<int>(type: "int", nullable: true),
                    Channel = table.Column<int>(type: "int", nullable: false),
                    Recipient = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SentAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ErrorMessage = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    ModificationDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreateBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NotificationLogs_Clients_ClientId",
                        column: x => x.ClientId,
                        principalSchema: "crm",
                        principalTable: "Clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NotificationLogs_Loans_LoanId",
                        column: x => x.LoanId,
                        principalSchema: "lending",
                        principalTable: "Loans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RefreshTokens",
                schema: "security",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Token = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsRevoked = table.Column<bool>(type: "bit", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    CreationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    ModificationDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreateBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RefreshTokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RefreshTokens_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SystemSettings",
                schema: "configuration",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Key = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    DataType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CreationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    ModificationDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreateBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SystemSettings", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Payments_IdempotencyKey",
                schema: "billing",
                table: "Payments",
                column: "IdempotencyKey",
                unique: true,
                filter: "[IdempotencyKey] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Loans_AssignedCollectorId",
                schema: "lending",
                table: "Loans",
                column: "AssignedCollectorId");

            migrationBuilder.CreateIndex(
                name: "IX_Loans_ClientId_Status",
                schema: "lending",
                table: "Loans",
                columns: new[] { "ClientId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Loans_ParentLoanId",
                schema: "lending",
                table: "Loans",
                column: "ParentLoanId");

            migrationBuilder.CreateIndex(
                name: "IX_Installments_LoanId_Status_DueDate",
                schema: "lending",
                table: "Installments",
                columns: new[] { "LoanId", "Status", "DueDate" });

            migrationBuilder.CreateIndex(
                name: "IX_NotificationLogs_ClientId_CreationDate",
                schema: "notifications",
                table: "NotificationLogs",
                columns: new[] { "ClientId", "CreationDate" });

            migrationBuilder.CreateIndex(
                name: "IX_NotificationLogs_LoanId",
                schema: "notifications",
                table: "NotificationLogs",
                column: "LoanId");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_Token",
                schema: "security",
                table: "RefreshTokens",
                column: "Token",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_UserId",
                schema: "security",
                table: "RefreshTokens",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_SystemSettings_Key",
                schema: "configuration",
                table: "SystemSettings",
                column: "Key",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Loans_Loans_ParentLoanId",
                schema: "lending",
                table: "Loans",
                column: "ParentLoanId",
                principalSchema: "lending",
                principalTable: "Loans",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Loans_Users_AssignedCollectorId",
                schema: "lending",
                table: "Loans",
                column: "AssignedCollectorId",
                principalSchema: "auth",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Loans_Loans_ParentLoanId",
                schema: "lending",
                table: "Loans");

            migrationBuilder.DropForeignKey(
                name: "FK_Loans_Users_AssignedCollectorId",
                schema: "lending",
                table: "Loans");

            migrationBuilder.DropTable(
                name: "NotificationLogs",
                schema: "notifications");

            migrationBuilder.DropTable(
                name: "RefreshTokens",
                schema: "security");

            migrationBuilder.DropTable(
                name: "SystemSettings",
                schema: "configuration");

            migrationBuilder.DropIndex(
                name: "IX_Payments_IdempotencyKey",
                schema: "billing",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_Loans_AssignedCollectorId",
                schema: "lending",
                table: "Loans");

            migrationBuilder.DropIndex(
                name: "IX_Loans_ClientId_Status",
                schema: "lending",
                table: "Loans");

            migrationBuilder.DropIndex(
                name: "IX_Loans_ParentLoanId",
                schema: "lending",
                table: "Loans");

            migrationBuilder.DropIndex(
                name: "IX_Installments_LoanId_Status_DueDate",
                schema: "lending",
                table: "Installments");

            migrationBuilder.DropColumn(
                name: "IdempotencyKey",
                schema: "billing",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "IsReversed",
                schema: "billing",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "ReversalReason",
                schema: "billing",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "ReversedDate",
                schema: "billing",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "AssignedCollectorId",
                schema: "lending",
                table: "Loans");

            migrationBuilder.DropColumn(
                name: "ParentLoanId",
                schema: "lending",
                table: "Loans");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                schema: "lending",
                table: "Loans");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                schema: "lending",
                table: "Installments");

            migrationBuilder.CreateIndex(
                name: "IX_Loans_ClientId",
                schema: "lending",
                table: "Loans",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_Installments_LoanId",
                schema: "lending",
                table: "Installments",
                column: "LoanId");
        }
    }
}
