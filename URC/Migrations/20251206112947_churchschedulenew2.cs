using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace URC.Migrations
{
    /// <inheritdoc />
    public partial class churchschedulenew2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "StartDate",
                table: "Absences",
                newName: "ToDate");

            migrationBuilder.RenameColumn(
                name: "EndDate",
                table: "Absences",
                newName: "FromDate");

            migrationBuilder.AlterColumn<string>(
                name: "Reason",
                table: "Absences",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsApproved",
                table: "Absences",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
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

            migrationBuilder.AlterColumn<string>(
                name: "Reason",
                table: "Absences",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");
        }
    }
}
