using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BookMyCab.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDocumentRejectionFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsRejected",
                table: "Documents",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "RejectedAt",
                table: "Documents",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RejectionReason",
                table: "Documents",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "IsRejected", table: "Documents");
            migrationBuilder.DropColumn(name: "RejectedAt", table: "Documents");
            migrationBuilder.DropColumn(name: "RejectionReason", table: "Documents");
        }
    }
}
