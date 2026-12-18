using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetClinicSystem.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddBreakAndBlockedSlots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<TimeSpan>(
                name: "BreakEndTime",
                table: "VeterinarianAvailabilities",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<TimeSpan>(
                name: "BreakStartTime",
                table: "VeterinarianAvailabilities",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "VeterinarianBlockedSlots",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    VeterinarianId = table.Column<int>(type: "INTEGER", nullable: false),
                    BlockedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    StartTime = table.Column<TimeSpan>(type: "TEXT", nullable: false),
                    EndTime = table.Column<TimeSpan>(type: "TEXT", nullable: false),
                    Reason = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VeterinarianBlockedSlots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VeterinarianBlockedSlots_Veterinarians_VeterinarianId",
                        column: x => x.VeterinarianId,
                        principalTable: "Veterinarians",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_VeterinarianBlockedSlots_VeterinarianId_BlockedDate",
                table: "VeterinarianBlockedSlots",
                columns: new[] { "VeterinarianId", "BlockedDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "VeterinarianBlockedSlots");

            migrationBuilder.DropColumn(
                name: "BreakEndTime",
                table: "VeterinarianAvailabilities");

            migrationBuilder.DropColumn(
                name: "BreakStartTime",
                table: "VeterinarianAvailabilities");
        }
    }
}
