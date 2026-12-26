using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CreditFlow.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddClientPhotoAndActionPhoneStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PhoneStatusAtAction",
                schema: "collections",
                table: "PortfolioAccountActions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PhotoUrl",
                schema: "crm",
                table: "Clients",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PhoneStatusAtAction",
                schema: "collections",
                table: "PortfolioAccountActions");

            migrationBuilder.DropColumn(
                name: "PhotoUrl",
                schema: "crm",
                table: "Clients");
        }
    }
}
