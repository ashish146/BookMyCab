using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BookMyCab.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCabTypeAmenities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "HasCharging",
                table: "CabTypes",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HasMusic",
                table: "CabTypes",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HasWifi",
                table: "CabTypes",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsAC",
                table: "CabTypes",
                type: "bit",
                nullable: false,
                defaultValue: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "HasCharging", table: "CabTypes");
            migrationBuilder.DropColumn(name: "HasMusic",    table: "CabTypes");
            migrationBuilder.DropColumn(name: "HasWifi",     table: "CabTypes");
            migrationBuilder.DropColumn(name: "IsAC",        table: "CabTypes");
        }
    }
}
