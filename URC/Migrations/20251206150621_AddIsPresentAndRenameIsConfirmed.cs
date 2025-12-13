using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace URC.Migrations
{
    /// <inheritdoc />
    public partial class AddIsPresentAndRenameIsConfirmed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ChurchRoleId",
                table: "ChurchSchedules",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_ChurchSchedules_ChurchRoleId",
                table: "ChurchSchedules",
                column: "ChurchRoleId");

            migrationBuilder.AddForeignKey(
                name: "FK_ChurchSchedules_ChurchRoles_ChurchRoleId",
                table: "ChurchSchedules",
                column: "ChurchRoleId",
                principalTable: "ChurchRoles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ChurchSchedules_ChurchRoles_ChurchRoleId",
                table: "ChurchSchedules");

            migrationBuilder.DropIndex(
                name: "IX_ChurchSchedules_ChurchRoleId",
                table: "ChurchSchedules");

            migrationBuilder.DropColumn(
                name: "ChurchRoleId",
                table: "ChurchSchedules");
        }
    }
}
