using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BookMyCab.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MultiRoleUserFlags : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Role is stored as string. Single-role names are unchanged so no row updates needed.
            // Give the seeded super-admin all three roles ("Admin, Driver, Customer" = flags ToString).
            migrationBuilder.Sql("UPDATE Users SET Role = 'Admin, Driver, Customer' WHERE Email = 'admin@bookmycab.com';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE Users SET Role = 'Admin' WHERE Email = 'admin@bookmycab.com';");
        }
    }
}
