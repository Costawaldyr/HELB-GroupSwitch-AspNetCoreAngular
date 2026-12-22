using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GroupSwitch.Data.Migrations
{
    /// <inheritdoc />
    public partial class HyperplanningBlocksAndSubGroups : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Old imports stored each Hyperplanning promotion as a group. That schedule data is a re-importable cache
            // and cannot be converted (the sub-group of each course was never stored), so it is cleared here.
            migrationBuilder.Sql("DELETE FROM [ScheduledSessions]");
            migrationBuilder.Sql("DELETE FROM [ScheduleCoverages]");

            // Groups created by those imports have no study block, no student and no change request.
            migrationBuilder.Sql(@"DELETE FROM [StudentGroups]
                WHERE [StudyBlockId] IS NULL
                  AND NOT EXISTS (SELECT 1 FROM [Assignments] WHERE [Assignments].[StudentGroupId] = [StudentGroups].[Id])
                  AND NOT EXISTS (SELECT 1 FROM [ChangeRequests] WHERE [ChangeRequests].[FromGroupId] = [StudentGroups].[Id] OR [ChangeRequests].[ToGroupId] = [StudentGroups].[Id])");

            migrationBuilder.DropForeignKey(
                name: "FK_ScheduleCoverages_StudentGroups_StudentGroupId",
                table: "ScheduleCoverages");

            migrationBuilder.DropForeignKey(
                name: "FK_ScheduledSessions_StudentGroups_StudentGroupId",
                table: "ScheduledSessions");

            migrationBuilder.DropIndex(
                name: "IX_ScheduledSessions_StudentGroupId_Start",
                table: "ScheduledSessions");

            migrationBuilder.RenameColumn(
                name: "StudentGroupId",
                table: "ScheduleCoverages",
                newName: "StudyBlockId");

            migrationBuilder.RenameIndex(
                name: "IX_ScheduleCoverages_StudentGroupId_AcademicYear_WeekNumber",
                table: "ScheduleCoverages",
                newName: "IX_ScheduleCoverages_StudyBlockId_AcademicYear_WeekNumber");

            migrationBuilder.AlterColumn<int>(
                name: "StudentGroupId",
                table: "ScheduledSessions",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "StudyBlockId",
                table: "ScheduledSessions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_ScheduledSessions_StudentGroupId",
                table: "ScheduledSessions",
                column: "StudentGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduledSessions_StudyBlockId_Start",
                table: "ScheduledSessions",
                columns: new[] { "StudyBlockId", "Start" });

            migrationBuilder.AddForeignKey(
                name: "FK_ScheduleCoverages_StudyBlocks_StudyBlockId",
                table: "ScheduleCoverages",
                column: "StudyBlockId",
                principalTable: "StudyBlocks",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ScheduledSessions_StudentGroups_StudentGroupId",
                table: "ScheduledSessions",
                column: "StudentGroupId",
                principalTable: "StudentGroups",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ScheduledSessions_StudyBlocks_StudyBlockId",
                table: "ScheduledSessions",
                column: "StudyBlockId",
                principalTable: "StudyBlocks",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ScheduleCoverages_StudyBlocks_StudyBlockId",
                table: "ScheduleCoverages");

            migrationBuilder.DropForeignKey(
                name: "FK_ScheduledSessions_StudentGroups_StudentGroupId",
                table: "ScheduledSessions");

            migrationBuilder.DropForeignKey(
                name: "FK_ScheduledSessions_StudyBlocks_StudyBlockId",
                table: "ScheduledSessions");

            migrationBuilder.DropIndex(
                name: "IX_ScheduledSessions_StudentGroupId",
                table: "ScheduledSessions");

            migrationBuilder.DropIndex(
                name: "IX_ScheduledSessions_StudyBlockId_Start",
                table: "ScheduledSessions");

            migrationBuilder.DropColumn(
                name: "StudyBlockId",
                table: "ScheduledSessions");

            migrationBuilder.RenameColumn(
                name: "StudyBlockId",
                table: "ScheduleCoverages",
                newName: "StudentGroupId");

            migrationBuilder.RenameIndex(
                name: "IX_ScheduleCoverages_StudyBlockId_AcademicYear_WeekNumber",
                table: "ScheduleCoverages",
                newName: "IX_ScheduleCoverages_StudentGroupId_AcademicYear_WeekNumber");

            migrationBuilder.AlterColumn<int>(
                name: "StudentGroupId",
                table: "ScheduledSessions",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ScheduledSessions_StudentGroupId_Start",
                table: "ScheduledSessions",
                columns: new[] { "StudentGroupId", "Start" });

            migrationBuilder.AddForeignKey(
                name: "FK_ScheduleCoverages_StudentGroups_StudentGroupId",
                table: "ScheduleCoverages",
                column: "StudentGroupId",
                principalTable: "StudentGroups",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ScheduledSessions_StudentGroups_StudentGroupId",
                table: "ScheduledSessions",
                column: "StudentGroupId",
                principalTable: "StudentGroups",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
