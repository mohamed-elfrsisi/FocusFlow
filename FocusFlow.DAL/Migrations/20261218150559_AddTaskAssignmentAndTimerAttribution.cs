using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FocusFlow.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddTaskAssignmentAndTimerAttribution : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Notifications_NotifType",
                table: "Notifications");

            migrationBuilder.AddColumn<DateTime>(
                name: "AssignedAt",
                table: "TeamTasks",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AssignedByUserId",
                table: "TeamTasks",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AssignedToUserId",
                table: "TeamTasks",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AssignmentStatus",
                table: "TeamTasks",
                type: "nvarchar(8)",
                maxLength: 8,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MemberPriority",
                table: "TeamTasks",
                type: "nvarchar(6)",
                maxLength: 6,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RespondedAt",
                table: "TeamTasks",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "AssignedAt",
                table: "SessionTasks",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AssignedByUserId",
                table: "SessionTasks",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AssignmentStatus",
                table: "SessionTasks",
                type: "nvarchar(8)",
                maxLength: 8,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MemberPriority",
                table: "SessionTasks",
                type: "nvarchar(6)",
                maxLength: 6,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RespondedAt",
                table: "SessionTasks",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LastTimerAction",
                table: "FocusSessions",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastTimerActionAt",
                table: "FocusSessions",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LastTimerActionByUserId",
                table: "FocusSessions",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_TeamTasks_AssignedByUserId",
                table: "TeamTasks",
                column: "AssignedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_TeamTasks_AssignedTo",
                table: "TeamTasks",
                column: "AssignedToUserId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_TeamTasks_AssignmentStatus",
                table: "TeamTasks",
                sql: "[AssignmentStatus] IS NULL OR [AssignmentStatus] IN ('Pending','Accepted','Rejected')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_TeamTasks_MemberPriority",
                table: "TeamTasks",
                sql: "[MemberPriority] IS NULL OR [MemberPriority] IN ('High','Medium','Low')");

            migrationBuilder.CreateIndex(
                name: "IX_SessionTasks_AssignedByUserId",
                table: "SessionTasks",
                column: "AssignedByUserId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SessionTasks_AssignmentStatus",
                table: "SessionTasks",
                sql: "[AssignmentStatus] IS NULL OR [AssignmentStatus] IN ('Pending','Accepted','Rejected')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SessionTasks_MemberPriority",
                table: "SessionTasks",
                sql: "[MemberPriority] IS NULL OR [MemberPriority] IN ('High','Medium','Low')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Notifications_NotifType",
                table: "Notifications",
                sql: "[NotifType] IN ('SessionStarted','JoinRequest','RequestAccepted','RequestRejected','Announcement','Mention','ThreadReply','DirectMessage','FriendRequest','FriendAccepted','SpamMuted','TaskAssigned')");

            migrationBuilder.CreateIndex(
                name: "IX_FocusSessions_LastTimerActionByUserId",
                table: "FocusSessions",
                column: "LastTimerActionByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_FocusSessions_Users_LastTimerActionByUserId",
                table: "FocusSessions",
                column: "LastTimerActionByUserId",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_SessionTasks_Users_AssignedByUserId",
                table: "SessionTasks",
                column: "AssignedByUserId",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_TeamTasks_Users_AssignedByUserId",
                table: "TeamTasks",
                column: "AssignedByUserId",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_TeamTasks_Users_AssignedToUserId",
                table: "TeamTasks",
                column: "AssignedToUserId",
                principalTable: "Users",
                principalColumn: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FocusSessions_Users_LastTimerActionByUserId",
                table: "FocusSessions");

            migrationBuilder.DropForeignKey(
                name: "FK_SessionTasks_Users_AssignedByUserId",
                table: "SessionTasks");

            migrationBuilder.DropForeignKey(
                name: "FK_TeamTasks_Users_AssignedByUserId",
                table: "TeamTasks");

            migrationBuilder.DropForeignKey(
                name: "FK_TeamTasks_Users_AssignedToUserId",
                table: "TeamTasks");

            migrationBuilder.DropIndex(
                name: "IX_TeamTasks_AssignedByUserId",
                table: "TeamTasks");

            migrationBuilder.DropIndex(
                name: "IX_TeamTasks_AssignedTo",
                table: "TeamTasks");

            migrationBuilder.DropCheckConstraint(
                name: "CK_TeamTasks_AssignmentStatus",
                table: "TeamTasks");

            migrationBuilder.DropCheckConstraint(
                name: "CK_TeamTasks_MemberPriority",
                table: "TeamTasks");

            migrationBuilder.DropIndex(
                name: "IX_SessionTasks_AssignedByUserId",
                table: "SessionTasks");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SessionTasks_AssignmentStatus",
                table: "SessionTasks");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SessionTasks_MemberPriority",
                table: "SessionTasks");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Notifications_NotifType",
                table: "Notifications");

            migrationBuilder.DropIndex(
                name: "IX_FocusSessions_LastTimerActionByUserId",
                table: "FocusSessions");

            migrationBuilder.DropColumn(
                name: "AssignedAt",
                table: "TeamTasks");

            migrationBuilder.DropColumn(
                name: "AssignedByUserId",
                table: "TeamTasks");

            migrationBuilder.DropColumn(
                name: "AssignedToUserId",
                table: "TeamTasks");

            migrationBuilder.DropColumn(
                name: "AssignmentStatus",
                table: "TeamTasks");

            migrationBuilder.DropColumn(
                name: "MemberPriority",
                table: "TeamTasks");

            migrationBuilder.DropColumn(
                name: "RespondedAt",
                table: "TeamTasks");

            migrationBuilder.DropColumn(
                name: "AssignedAt",
                table: "SessionTasks");

            migrationBuilder.DropColumn(
                name: "AssignedByUserId",
                table: "SessionTasks");

            migrationBuilder.DropColumn(
                name: "AssignmentStatus",
                table: "SessionTasks");

            migrationBuilder.DropColumn(
                name: "MemberPriority",
                table: "SessionTasks");

            migrationBuilder.DropColumn(
                name: "RespondedAt",
                table: "SessionTasks");

            migrationBuilder.DropColumn(
                name: "LastTimerAction",
                table: "FocusSessions");

            migrationBuilder.DropColumn(
                name: "LastTimerActionAt",
                table: "FocusSessions");

            migrationBuilder.DropColumn(
                name: "LastTimerActionByUserId",
                table: "FocusSessions");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Notifications_NotifType",
                table: "Notifications",
                sql: "[NotifType] IN ('SessionStarted','JoinRequest','RequestAccepted','RequestRejected','Announcement','Mention','ThreadReply','DirectMessage','FriendRequest','FriendAccepted','SpamMuted')");
        }
    }
}
