using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace URC.Migrations
{
    /// <inheritdoc />
    public partial class UpdateChurchSettingsModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "PlanWeeksAhead",
                table: "ChurchSettings",
                newName: "ChurchId");

            migrationBuilder.RenameColumn(
                name: "EffectiveDate",
                table: "ChurchSettings",
                newName: "CreatedDate");

            migrationBuilder.AlterColumn<TimeSpan>(
                name: "ServiceStartTime",
                table: "ChurchSettings",
                type: "time",
                nullable: true,
                oldClrType: typeof(TimeSpan),
                oldType: "time");

            migrationBuilder.AlterColumn<int>(
                name: "ServiceDay",
                table: "ChurchSettings",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "ChurchSettings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ProgramType",
                table: "ChurchSettings",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "Churches",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    City = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Address = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Churches", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ChurchSettings_ChurchId",
                table: "ChurchSettings",
                column: "ChurchId");

            migrationBuilder.AddForeignKey(
                name: "FK_ChurchSettings_Churches_ChurchId",
                table: "ChurchSettings",
                column: "ChurchId",
                principalTable: "Churches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ChurchSettings_Churches_ChurchId",
                table: "ChurchSettings");

            migrationBuilder.DropTable(
                name: "Churches");

            migrationBuilder.DropIndex(
                name: "IX_ChurchSettings_ChurchId",
                table: "ChurchSettings");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "ChurchSettings");

            migrationBuilder.DropColumn(
                name: "ProgramType",
                table: "ChurchSettings");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "ChurchSettings",
                newName: "EffectiveDate");

            migrationBuilder.RenameColumn(
                name: "ChurchId",
                table: "ChurchSettings",
                newName: "PlanWeeksAhead");

            migrationBuilder.AlterColumn<TimeSpan>(
                name: "ServiceStartTime",
                table: "ChurchSettings",
                type: "time",
                nullable: false,
                defaultValue: new TimeSpan(0, 0, 0, 0, 0),
                oldClrType: typeof(TimeSpan),
                oldType: "time",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "ServiceDay",
                table: "ChurchSettings",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
