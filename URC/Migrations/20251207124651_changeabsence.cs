using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace URC.Migrations
{
    /// <inheritdoc />
    public partial class changeabsence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsConfirmed",
                table: "ChurchScheduleAssignments");

            migrationBuilder.DropColumn(
                name: "IsPresent",
                table: "ChurchScheduleAssignments");

            migrationBuilder.DropColumn(
                name: "IsApproved",
                table: "Absences");

            migrationBuilder.RenameColumn(
                name: "ToDate",
                table: "Absences",
                newName: "StartDate");

            migrationBuilder.RenameColumn(
                name: "FromDate",
                table: "Absences",
                newName: "EndDate");

            migrationBuilder.AddColumn<int>(
                name: "Status",
                table: "ChurchScheduleAssignments",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<string>(
                name: "Reason",
                table: "Absences",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Status",
                table: "ChurchScheduleAssignments");

            migrationBuilder.RenameColumn(
                name: "StartDate",
                table: "Absences",
                newName: "ToDate");

            migrationBuilder.RenameColumn(
                name: "EndDate",
                table: "Absences",
                newName: "FromDate");

            migrationBuilder.AddColumn<bool>(
                name: "IsConfirmed",
                table: "ChurchScheduleAssignments",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsPresent",
                table: "ChurchScheduleAssignments",
                type: "bit",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Reason",
                table: "Absences",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsApproved",
                table: "Absences",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }
    }
}
