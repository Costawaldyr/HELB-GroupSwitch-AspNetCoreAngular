using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GroupSwitch.Data.Migrations
{
    /// <inheritdoc />
    public partial class StudentGroupsPerBlock : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_StudentGroups_Name",
                table: "StudentGroups");

            migrationBuilder.DropIndex(
                name: "IX_StudentGroups_StudyBlockId",
                table: "StudentGroups");

            migrationBuilder.CreateIndex(
                name: "IX_StudentGroups_StudyBlockId_Name",
                table: "StudentGroups",
                columns: new[] { "StudyBlockId", "Name" },
                unique: true,
                filter: "[StudyBlockId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StudentGroups_Capacity_Positive",
                table: "StudentGroups",
                sql: "[Capacity] IS NULL OR [Capacity] > 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_StudentGroups_StudyBlockId_Name",
                table: "StudentGroups");

            migrationBuilder.DropCheckConstraint(
                name: "CK_StudentGroups_Capacity_Positive",
                table: "StudentGroups");

            migrationBuilder.CreateIndex(
                name: "IX_StudentGroups_Name",
                table: "StudentGroups",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentGroups_StudyBlockId",
                table: "StudentGroups",
                column: "StudyBlockId");
        }
    }
}
