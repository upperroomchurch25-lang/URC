using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace URC.Migrations
{
    /// <inheritdoc />
    public partial class FixSchedule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ChurchSchedules_ChurchRoles_ChurchRoleId",
                table: "ChurchSchedules");

            migrationBuilder.DropIndex(
                name: "IX_ChurchSchedules_ChurchRoleId",
                table: "ChurchSchedules");

            migrationBuilder.DropColumn(
                name: "Key",
                table: "ChurchSettings");

            migrationBuilder.DropColumn(
                name: "SmtpHost",
                table: "ChurchSettings");

            migrationBuilder.DropColumn(
                name: "SmtpPassword",
                table: "ChurchSettings");

            migrationBuilder.DropColumn(
                name: "SmtpUser",
                table: "ChurchSettings");

            migrationBuilder.DropColumn(
                name: "Value",
                table: "ChurchSettings");

            migrationBuilder.DropColumn(
                name: "ChurchRoleId",
                table: "ChurchSchedules");

            migrationBuilder.RenameColumn(
                name: "SmtpPort",
                table: "ChurchSettings",
                newName: "ServiceDay");

            migrationBuilder.AddColumn<string>(
                name: "Reason",
                table: "UserAvailabilities",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PlanWeeksAhead",
                table: "ChurchSettings",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "ChurchRoles",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Reason",
                table: "UserAvailabilities");

            migrationBuilder.DropColumn(
                name: "PlanWeeksAhead",
                table: "ChurchSettings");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "ChurchRoles");

            migrationBuilder.RenameColumn(
                name: "ServiceDay",
                table: "ChurchSettings",
                newName: "SmtpPort");

            migrationBuilder.AddColumn<string>(
                name: "Key",
                table: "ChurchSettings",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SmtpHost",
                table: "ChurchSettings",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SmtpPassword",
                table: "ChurchSettings",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SmtpUser",
                table: "ChurchSettings",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Value",
                table: "ChurchSettings",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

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
    }
}
