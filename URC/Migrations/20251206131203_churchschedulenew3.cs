using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace URC.Migrations
{
    /// <inheritdoc />
    public partial class churchschedulenew3 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ChurchScheduleAssignments_ChurchRoles_ChurchRoleId",
                table: "ChurchScheduleAssignments");

            migrationBuilder.DropForeignKey(
                name: "FK_ChurchSchedules_ChurchRoles_ChurchRoleId",
                table: "ChurchSchedules");

            migrationBuilder.DropIndex(
                name: "IX_ChurchSchedules_ChurchRoleId",
                table: "ChurchSchedules");

            migrationBuilder.DropColumn(
                name: "ChurchRoleId",
                table: "ChurchSchedules");

            migrationBuilder.AddColumn<string>(
                name: "ApplicationUserId",
                table: "ChurchScheduleAssignments",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChurchScheduleAssignments_ApplicationUserId",
                table: "ChurchScheduleAssignments",
                column: "ApplicationUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_ChurchScheduleAssignments_AspNetUsers_ApplicationUserId",
                table: "ChurchScheduleAssignments",
                column: "ApplicationUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ChurchScheduleAssignments_ChurchRoles_ChurchRoleId",
                table: "ChurchScheduleAssignments",
                column: "ChurchRoleId",
                principalTable: "ChurchRoles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ChurchScheduleAssignments_AspNetUsers_ApplicationUserId",
                table: "ChurchScheduleAssignments");

            migrationBuilder.DropForeignKey(
                name: "FK_ChurchScheduleAssignments_ChurchRoles_ChurchRoleId",
                table: "ChurchScheduleAssignments");

            migrationBuilder.DropIndex(
                name: "IX_ChurchScheduleAssignments_ApplicationUserId",
                table: "ChurchScheduleAssignments");

            migrationBuilder.DropColumn(
                name: "ApplicationUserId",
                table: "ChurchScheduleAssignments");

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
                name: "FK_ChurchScheduleAssignments_ChurchRoles_ChurchRoleId",
                table: "ChurchScheduleAssignments",
                column: "ChurchRoleId",
                principalTable: "ChurchRoles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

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
