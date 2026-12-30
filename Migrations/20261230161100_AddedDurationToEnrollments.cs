using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GadwalakMimic.Migrations
{
    /// <inheritdoc />
    public partial class AddedDurationToEnrollments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Duration",
                table: "ExamEnrollments",
                type: "int",
                nullable: false,
                defaultValue: 120);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Duration",
                table: "ExamEnrollments");
        }
    }
}
