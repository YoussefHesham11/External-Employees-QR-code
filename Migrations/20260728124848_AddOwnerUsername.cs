using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ElsewedyQRCodeApp.Migrations
{
    /// <inheritdoc />
    public partial class AddOwnerUsername : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "OwnerUsername",
                table: "ExternalEmployees",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OwnerUsername",
                table: "ExternalEmployees");
        }
    }
}
