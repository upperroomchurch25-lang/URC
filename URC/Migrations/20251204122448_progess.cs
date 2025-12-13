using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace URC.Migrations
{
    /// <inheritdoc />
    public partial class progess : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SystemProgress",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SettingsConfigured = table.Column<bool>(type: "bit", nullable: false),
                    RolesDefined = table.Column<bool>(type: "bit", nullable: false),
                    UsersAssigned = table.Column<bool>(type: "bit", nullable: false),
                    AbsencesRecorded = table.Column<bool>(type: "bit", nullable: false),
                    ScheduleGenerated = table.Column<bool>(type: "bit", nullable: false),
                    ScheduleConfirmed = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SystemProgress", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SystemProgress");
        }
    }
}
