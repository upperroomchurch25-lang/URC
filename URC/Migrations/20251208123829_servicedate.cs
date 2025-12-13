using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace URC.Migrations
{
    /// <inheritdoc />
    public partial class servicedate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ServiceDay",
                table: "ChurchSettings");

            migrationBuilder.AddColumn<DateTime>(
                name: "ServiceDate",
                table: "ChurchSettings",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ServiceDate",
                table: "ChurchSettings");

            migrationBuilder.AddColumn<int>(
                name: "ServiceDay",
                table: "ChurchSettings",
                type: "int",
                nullable: true);
        }
    }
}
