using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestionProjet.Migrations
{
    /// <inheritdoc />
    public partial class mig3 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MeetingAttendees_Users_UserId",
                table: "MeetingAttendees");

            migrationBuilder.DropForeignKey(
                name: "FK_MeetingDecisions_Tasks_TaskItemId",
                table: "MeetingDecisions");

            migrationBuilder.DropForeignKey(
                name: "FK_Meetings_Projects_ProjectId",
                table: "Meetings");

            migrationBuilder.AddForeignKey(
                name: "FK_MeetingAttendees_Users_UserId",
                table: "MeetingAttendees",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_MeetingDecisions_Tasks_TaskItemId",
                table: "MeetingDecisions",
                column: "TaskItemId",
                principalTable: "Tasks",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Meetings_Projects_ProjectId",
                table: "Meetings",
                column: "ProjectId",
                principalTable: "Projects",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MeetingAttendees_Users_UserId",
                table: "MeetingAttendees");

            migrationBuilder.DropForeignKey(
                name: "FK_MeetingDecisions_Tasks_TaskItemId",
                table: "MeetingDecisions");

            migrationBuilder.DropForeignKey(
                name: "FK_Meetings_Projects_ProjectId",
                table: "Meetings");

            migrationBuilder.AddForeignKey(
                name: "FK_MeetingAttendees_Users_UserId",
                table: "MeetingAttendees",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_MeetingDecisions_Tasks_TaskItemId",
                table: "MeetingDecisions",
                column: "TaskItemId",
                principalTable: "Tasks",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Meetings_Projects_ProjectId",
                table: "Meetings",
                column: "ProjectId",
                principalTable: "Projects",
                principalColumn: "Id");
        }
    }
}
