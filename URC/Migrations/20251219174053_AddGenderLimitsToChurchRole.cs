using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace URC.Migrations
{
    /// <inheritdoc />
    public partial class AddGenderLimitsToChurchRole : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RequiredMen",
                table: "ChurchRoles",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "RequiredWomen",
                table: "ChurchRoles",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Gender",
                table: "AspNetUsers",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RequiredMen",
                table: "ChurchRoles");

            migrationBuilder.DropColumn(
                name: "RequiredWomen",
                table: "ChurchRoles");

            migrationBuilder.DropColumn(
                name: "Gender",
                table: "AspNetUsers");
        }
    }
}
