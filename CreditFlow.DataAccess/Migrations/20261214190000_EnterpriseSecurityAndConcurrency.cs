using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CreditFlow.DataAccess.Migrations
{
    [DbContext(typeof(CreditFlowDbContext))]
    [Migration("20261214190000_EnterpriseSecurityAndConcurrency")]
    public partial class EnterpriseSecurityAndConcurrency : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(name: "security");
            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                schema: "lending",
                table: "Loans",
                type: "rowversion",
                rowVersion: true,
                nullable: false);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                schema: "lending",
                table: "Installments",
                type: "rowversion",
                rowVersion: true,
                nullable: false);

            migrationBuilder.AddColumn<string>(name: "IdempotencyKey", schema: "billing", table: "Payments", type: "nvarchar(100)", maxLength: 100, nullable: true);
            migrationBuilder.AddColumn<bool>(name: "IsReversed", schema: "billing", table: "Payments", type: "bit", nullable: false, defaultValue: false);
            migrationBuilder.AddColumn<DateTime>(name: "ReversedDate", schema: "billing", table: "Payments", type: "datetime2", nullable: true);
            migrationBuilder.AddColumn<string>(name: "ReversalReason", schema: "billing", table: "Payments", type: "nvarchar(500)", maxLength: 500, nullable: true);

            migrationBuilder.CreateTable(
                name: "RefreshTokens",
                schema: "security",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                    Token = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsRevoked = table.Column<bool>(type: "bit", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    CreationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreateBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    ModificationDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RefreshTokens", x => x.Id);
                    table.ForeignKey("FK_RefreshTokens_Users_UserId", x => x.UserId, principalSchema: "auth", principalTable: "Users", principalColumn: "Id", onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(name: "IX_Loans_ClientId_Status", schema: "lending", table: "Loans", columns: new[] { "ClientId", "Status" });
            migrationBuilder.CreateIndex(name: "IX_Installments_LoanId_Status_DueDate", schema: "lending", table: "Installments", columns: new[] { "LoanId", "Status", "DueDate" });
            migrationBuilder.CreateIndex(name: "IX_Payments_IdempotencyKey", schema: "billing", table: "Payments", column: "IdempotencyKey", unique: true, filter: "[IdempotencyKey] IS NOT NULL");
            migrationBuilder.CreateIndex(name: "IX_RefreshTokens_Token", schema: "security", table: "RefreshTokens", column: "Token", unique: true);
            migrationBuilder.CreateIndex(name: "IX_RefreshTokens_UserId", schema: "security", table: "RefreshTokens", column: "UserId");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "RefreshTokens", schema: "security");
            migrationBuilder.DropIndex(name: "IX_Loans_ClientId_Status", schema: "lending", table: "Loans");
            migrationBuilder.DropIndex(name: "IX_Installments_LoanId_Status_DueDate", schema: "lending", table: "Installments");
            migrationBuilder.DropIndex(name: "IX_Payments_IdempotencyKey", schema: "billing", table: "Payments");
            migrationBuilder.DropColumn(name: "RowVersion", schema: "lending", table: "Loans");
            migrationBuilder.DropColumn(name: "RowVersion", schema: "lending", table: "Installments");
            migrationBuilder.DropColumn(name: "IdempotencyKey", schema: "billing", table: "Payments");
            migrationBuilder.DropColumn(name: "IsReversed", schema: "billing", table: "Payments");
            migrationBuilder.DropColumn(name: "ReversedDate", schema: "billing", table: "Payments");
            migrationBuilder.DropColumn(name: "ReversalReason", schema: "billing", table: "Payments");
        }
    }
}
