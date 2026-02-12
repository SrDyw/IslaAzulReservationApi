using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IslaAzulReservationApi.Migrations
{
    /// <inheritdoc />
    public partial class Vip : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsVip",
                table: "Clients",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsVip",
                table: "Clients");
        }
    }
}
