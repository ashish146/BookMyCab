using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BookMyCab.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMoreCabTypeAmenities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "HasAirbags",
                table: "CabTypes",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HasBottledWater",
                table: "CabTypes",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HasCashlessPayment",
                table: "CabTypes",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HasFirstAid",
                table: "CabTypes",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HasGPS",
                table: "CabTypes",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HasLuggage",
                table: "CabTypes",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HasSunshade",
                table: "CabTypes",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HasTissueBox",
                table: "CabTypes",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HasAirbags",
                table: "CabTypes");

            migrationBuilder.DropColumn(
                name: "HasBottledWater",
                table: "CabTypes");

            migrationBuilder.DropColumn(
                name: "HasCashlessPayment",
                table: "CabTypes");

            migrationBuilder.DropColumn(
                name: "HasFirstAid",
                table: "CabTypes");

            migrationBuilder.DropColumn(
                name: "HasGPS",
                table: "CabTypes");

            migrationBuilder.DropColumn(
                name: "HasLuggage",
                table: "CabTypes");

            migrationBuilder.DropColumn(
                name: "HasSunshade",
                table: "CabTypes");

            migrationBuilder.DropColumn(
                name: "HasTissueBox",
                table: "CabTypes");
        }
    }
}
