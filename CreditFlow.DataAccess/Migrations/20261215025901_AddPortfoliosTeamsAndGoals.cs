using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CreditFlow.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddPortfoliosTeamsAndGoals : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "collections");

            migrationBuilder.EnsureSchema(
                name: "portfolios");

            migrationBuilder.AddColumn<int>(
                name: "TeamId",
                schema: "auth",
                table: "Users",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CollectorTeams",
                schema: "portfolios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    SupervisorUserId = table.Column<int>(type: "int", nullable: true),
                    Currency = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false, defaultValue: "DOP"),
                    TeamGoalAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    GoalDueDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    CreationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    ModificationDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreateBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CollectorTeams", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CollectorTeams_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CollectorTeams_Users_SupervisorUserId",
                        column: x => x.SupervisorUserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PortfolioBatches",
                schema: "portfolios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    BatchCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    SourceEntity = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false, defaultValue: "DOP"),
                    CollectionType = table.Column<int>(type: "int", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    FileType = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    TotalRecords = table.Column<int>(type: "int", nullable: false),
                    ValidRecords = table.Column<int>(type: "int", nullable: false),
                    InvalidRecords = table.Column<int>(type: "int", nullable: false),
                    TotalDebtAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ImportedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    ModificationDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreateBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PortfolioBatches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PortfolioBatches_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PortfolioMappingTemplates",
                schema: "portfolios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    SourceEntity = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false, defaultValue: "DOP"),
                    ColumnMappingJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    ModificationDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreateBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PortfolioMappingTemplates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PortfolioMappingTemplates_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CollectorGoals",
                schema: "collections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    TeamId = table.Column<int>(type: "int", nullable: true),
                    CollectionGoalAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TargetClientsCount = table.Column<int>(type: "int", nullable: false),
                    GoalDueDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false, defaultValue: "DOP"),
                    IsCurrent = table.Column<bool>(type: "bit", nullable: false),
                    CreationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    ModificationDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreateBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CollectorGoals", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CollectorGoals_CollectorTeams_TeamId",
                        column: x => x.TeamId,
                        principalSchema: "portfolios",
                        principalTable: "CollectorTeams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CollectorGoals_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CollectorGoals_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PortfolioAccounts",
                schema: "portfolios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    PortfolioBatchId = table.Column<int>(type: "int", nullable: false),
                    ExternalAccountNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DocumentNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    DebtorName = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    SecondaryPhone = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ProductName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    PrincipalBalance = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    InterestBalance = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    LateFeeBalance = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalDebt = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DaysPastDue = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    AssignedCollectorId = table.Column<int>(type: "int", nullable: true),
                    AssignedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastActionDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NextPromiseDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NextPromiseAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ExtraDataJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClientId = table.Column<int>(type: "int", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    ModificationDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreateBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PortfolioAccounts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PortfolioAccounts_Clients_ClientId",
                        column: x => x.ClientId,
                        principalSchema: "crm",
                        principalTable: "Clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PortfolioAccounts_PortfolioBatches_PortfolioBatchId",
                        column: x => x.PortfolioBatchId,
                        principalSchema: "portfolios",
                        principalTable: "PortfolioBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PortfolioAccounts_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PortfolioAccounts_Users_AssignedCollectorId",
                        column: x => x.AssignedCollectorId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PortfolioAccountActions",
                schema: "collections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    PortfolioAccountId = table.Column<int>(type: "int", nullable: false),
                    ActionDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Channel = table.Column<int>(type: "int", nullable: false),
                    Outcome = table.Column<int>(type: "int", nullable: false),
                    ResultingStatus = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    PromiseDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PromisedAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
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
                    table.PrimaryKey("PK_PortfolioAccountActions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PortfolioAccountActions_PortfolioAccounts_PortfolioAccountId",
                        column: x => x.PortfolioAccountId,
                        principalSchema: "portfolios",
                        principalTable: "PortfolioAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PortfolioAccountActions_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PortfolioAccountActions_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Users_TeamId",
                schema: "auth",
                table: "Users",
                column: "TeamId");

            migrationBuilder.CreateIndex(
                name: "IX_CollectorGoals_TeamId",
                schema: "collections",
                table: "CollectorGoals",
                column: "TeamId");

            migrationBuilder.CreateIndex(
                name: "IX_CollectorGoals_TenantId_UserId_IsCurrent",
                schema: "collections",
                table: "CollectorGoals",
                columns: new[] { "TenantId", "UserId", "IsCurrent" });

            migrationBuilder.CreateIndex(
                name: "IX_CollectorGoals_UserId",
                schema: "collections",
                table: "CollectorGoals",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_CollectorTeams_SupervisorUserId",
                schema: "portfolios",
                table: "CollectorTeams",
                column: "SupervisorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_CollectorTeams_TenantId_Name",
                schema: "portfolios",
                table: "CollectorTeams",
                columns: new[] { "TenantId", "Name" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioAccountActions_CreatedByUserId",
                schema: "collections",
                table: "PortfolioAccountActions",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioAccountActions_PortfolioAccountId",
                schema: "collections",
                table: "PortfolioAccountActions",
                column: "PortfolioAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioAccountActions_TenantId_PortfolioAccountId_ActionDate",
                schema: "collections",
                table: "PortfolioAccountActions",
                columns: new[] { "TenantId", "PortfolioAccountId", "ActionDate" });

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioAccounts_AssignedCollectorId",
                schema: "portfolios",
                table: "PortfolioAccounts",
                column: "AssignedCollectorId");

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioAccounts_ClientId",
                schema: "portfolios",
                table: "PortfolioAccounts",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioAccounts_PortfolioBatchId",
                schema: "portfolios",
                table: "PortfolioAccounts",
                column: "PortfolioBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioAccounts_TenantId_AssignedCollectorId_Status",
                schema: "portfolios",
                table: "PortfolioAccounts",
                columns: new[] { "TenantId", "AssignedCollectorId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioAccounts_TenantId_DocumentNumber",
                schema: "portfolios",
                table: "PortfolioAccounts",
                columns: new[] { "TenantId", "DocumentNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioAccounts_TenantId_PortfolioBatchId_ExternalAccountNumber",
                schema: "portfolios",
                table: "PortfolioAccounts",
                columns: new[] { "TenantId", "PortfolioBatchId", "ExternalAccountNumber" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioBatches_TenantId_BatchCode",
                schema: "portfolios",
                table: "PortfolioBatches",
                columns: new[] { "TenantId", "BatchCode" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioMappingTemplates_TenantId_Name",
                schema: "portfolios",
                table: "PortfolioMappingTemplates",
                columns: new[] { "TenantId", "Name" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.AddForeignKey(
                name: "FK_Users_CollectorTeams_TeamId",
                schema: "auth",
                table: "Users",
                column: "TeamId",
                principalSchema: "portfolios",
                principalTable: "CollectorTeams",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Users_CollectorTeams_TeamId",
                schema: "auth",
                table: "Users");

            migrationBuilder.DropTable(
                name: "CollectorGoals",
                schema: "collections");

            migrationBuilder.DropTable(
                name: "PortfolioAccountActions",
                schema: "collections");

            migrationBuilder.DropTable(
                name: "PortfolioMappingTemplates",
                schema: "portfolios");

            migrationBuilder.DropTable(
                name: "CollectorTeams",
                schema: "portfolios");

            migrationBuilder.DropTable(
                name: "PortfolioAccounts",
                schema: "portfolios");

            migrationBuilder.DropTable(
                name: "PortfolioBatches",
                schema: "portfolios");

            migrationBuilder.DropIndex(
                name: "IX_Users_TeamId",
                schema: "auth",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "TeamId",
                schema: "auth",
                table: "Users");
        }
    }
}
