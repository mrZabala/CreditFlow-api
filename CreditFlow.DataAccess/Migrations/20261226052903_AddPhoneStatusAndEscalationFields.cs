using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CreditFlow.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddPhoneStatusAndEscalationFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ClientPhones_TenantId_ClientId_IsPrimary",
                schema: "crm",
                table: "ClientPhones");

            migrationBuilder.AddColumn<DateTime>(
                name: "EscalatedAt",
                schema: "portfolios",
                table: "PortfolioAccounts",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RefusalReason",
                schema: "portfolios",
                table: "PortfolioAccounts",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PhoneUsed",
                schema: "collections",
                table: "PortfolioAccountActions",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AttemptCount",
                schema: "crm",
                table: "ClientPhones",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastAttemptAt",
                schema: "crm",
                table: "ClientPhones",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Relationship",
                schema: "crm",
                table: "ClientPhones",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Status",
                schema: "crm",
                table: "ClientPhones",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "SuccessfulContacts",
                schema: "crm",
                table: "ClientPhones",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_ClientPhones_TenantId_ClientId_Status_IsPrimary",
                schema: "crm",
                table: "ClientPhones",
                columns: new[] { "TenantId", "ClientId", "Status", "IsPrimary" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ClientPhones_TenantId_ClientId_Status_IsPrimary",
                schema: "crm",
                table: "ClientPhones");

            migrationBuilder.DropColumn(
                name: "EscalatedAt",
                schema: "portfolios",
                table: "PortfolioAccounts");

            migrationBuilder.DropColumn(
                name: "RefusalReason",
                schema: "portfolios",
                table: "PortfolioAccounts");

            migrationBuilder.DropColumn(
                name: "PhoneUsed",
                schema: "collections",
                table: "PortfolioAccountActions");

            migrationBuilder.DropColumn(
                name: "AttemptCount",
                schema: "crm",
                table: "ClientPhones");

            migrationBuilder.DropColumn(
                name: "LastAttemptAt",
                schema: "crm",
                table: "ClientPhones");

            migrationBuilder.DropColumn(
                name: "Relationship",
                schema: "crm",
                table: "ClientPhones");

            migrationBuilder.DropColumn(
                name: "Status",
                schema: "crm",
                table: "ClientPhones");

            migrationBuilder.DropColumn(
                name: "SuccessfulContacts",
                schema: "crm",
                table: "ClientPhones");

            migrationBuilder.CreateIndex(
                name: "IX_ClientPhones_TenantId_ClientId_IsPrimary",
                schema: "crm",
                table: "ClientPhones",
                columns: new[] { "TenantId", "ClientId", "IsPrimary" });
        }
    }
}
