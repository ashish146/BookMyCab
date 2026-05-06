using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BookMyCab.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCouponIsOneTimePerUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsOneTimePerUser",
                table: "Coupons",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsOneTimePerUser",
                table: "Coupons");
        }
    }
}
