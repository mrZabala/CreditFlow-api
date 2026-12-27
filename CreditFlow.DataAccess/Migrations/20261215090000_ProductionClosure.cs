using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CreditFlow.DataAccess.Migrations
{
    [DbContext(typeof(CreditFlowDbContext))]
    [Migration("20261215090000_ProductionClosure")]
    public partial class ProductionClosure : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(name: "configuration");
            migrationBuilder.EnsureSchema(name: "notifications");

            migrationBuilder.AddColumn<int>(name: "ParentLoanId", schema: "lending", table: "Loans", type: "int", nullable: true);
            migrationBuilder.AddColumn<int>(name: "AssignedCollectorId", schema: "lending", table: "Loans", type: "int", nullable: true);

            migrationBuilder.CreateTable(
                name: "SystemSettings",
                schema: "configuration",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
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
                }, constraints: table => table.PrimaryKey("PK_SystemSettings", x => x.Id));

            migrationBuilder.CreateTable(
                name: "NotificationLogs",
                schema: "notifications",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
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
                }, constraints: table =>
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

            migrationBuilder.CreateIndex(name: "IX_Loans_ParentLoanId", schema: "lending", table: "Loans", column: "ParentLoanId");
            migrationBuilder.CreateIndex(name: "IX_Loans_AssignedCollectorId", schema: "lending", table: "Loans", column: "AssignedCollectorId");
            migrationBuilder.CreateIndex(name: "IX_SystemSettings_Key", schema: "configuration", table: "SystemSettings", column: "Key", unique: true);
            migrationBuilder.CreateIndex(name: "IX_NotificationLogs_ClientId_CreationDate", schema: "notifications", table: "NotificationLogs", columns: new[] { "ClientId", "CreationDate" });
            migrationBuilder.CreateIndex(name: "IX_NotificationLogs_LoanId", schema: "notifications", table: "NotificationLogs", column: "LoanId");
            migrationBuilder.AddForeignKey(
                name: "FK_Loans_ParentLoan",
                schema: "lending",
                table: "Loans",
                column: "ParentLoanId",
                principalSchema: "lending",
                principalTable: "Loans",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
            migrationBuilder.AddForeignKey(
                name: "FK_Loans_AssignedCollector",
                schema: "lending",
                table: "Loans",
                column: "AssignedCollectorId",
                principalSchema: "auth",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(name: "FK_Loans_ParentLoan", schema: "lending", table: "Loans");
            migrationBuilder.DropForeignKey(name: "FK_Loans_AssignedCollector", schema: "lending", table: "Loans");
            migrationBuilder.DropTable("NotificationLogs", "notifications");
            migrationBuilder.DropTable("SystemSettings", "configuration");
            migrationBuilder.DropIndex("IX_Loans_ParentLoanId", "lending", "Loans");
            migrationBuilder.DropIndex("IX_Loans_AssignedCollectorId", "lending", "Loans");
            migrationBuilder.DropColumn("ParentLoanId", "lending", "Loans");
            migrationBuilder.DropColumn("AssignedCollectorId", "lending", "Loans");
        }
    }
}
