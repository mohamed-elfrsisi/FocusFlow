using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FocusFlow.DAL.Migrations;

/// <inheritdoc />
public partial class _20261204040114_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AuditLogs",
            columns: table => new
            {
                AuditLogId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                AdminUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                AdminEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                Action = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                TargetType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                TargetId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                Details = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuditLogs", x => x.AuditLogId);
            });

        migrationBuilder.CreateTable(
            name: "AuthEvents",
            columns: table => new
            {
                AuthEventId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                EventType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                Provider = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                IpAddress = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuthEvents", x => x.AuthEventId);
                table.CheckConstraint("CK_AuthEvents_EventType", "[EventType] IN ('LoginSuccess','LoginFailed','PasswordResetRequested','PasswordResetCompleted','OAuthSuccess','OAuthFailure')");
            });

        migrationBuilder.CreateTable(
            name: "EmailLogs",
            columns: table => new
            {
                EmailLogId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ToEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                Subject = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                Type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValueSql: "'Sent'"),
                Error = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EmailLogs", x => x.EmailLogId);
                table.CheckConstraint("CK_EmailLogs_Status", "[Status] IN ('Sent','Failed')");
            });

        migrationBuilder.CreateTable(
            name: "Reports",
            columns: table => new
            {
                ReportId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ReporterId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                TargetType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                TargetId = table.Column<int>(type: "int", nullable: false),
                Reason = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Details = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false, defaultValueSql: "'Open'"),
                ResolutionNote = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                ResolvedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                ResolvedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Reports", x => x.ReportId);
                table.CheckConstraint("CK_Reports_Status", "[Status] IN ('Open','Resolved','Dismissed')");
            });

        migrationBuilder.CreateTable(
            name: "Users",
            columns: table => new
            {
                UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                FullName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                PasswordHash = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                EmailVerified = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                EmailVerifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                Role = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false, defaultValueSql: "'User'"),
                IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                LastLoginAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                LastActiveAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                ProfileImage = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                EmailNotificationsEnabled = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Users", x => x.UserId);
                table.UniqueConstraint("UQ_Users_Email", x => x.Email);
                table.CheckConstraint("CK_Users_Role", "[Role] IN ('User','Admin')");
            });

        migrationBuilder.CreateTable(
            name: "ExternalLogins",
            columns: table => new
            {
                ExternalLoginId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                Provider = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                ProviderKey = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ExternalLogins", x => x.ExternalLoginId);
                table.ForeignKey(
                    name: "FK_ExternalLogins_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Goals",
            columns: table => new
            {
                GoalId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                GoalType = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: false),
                TargetTasks = table.Column<int>(type: "int", nullable: false),
                StartDate = table.Column<DateOnly>(type: "date", nullable: false, defaultValueSql: "CAST(SYSUTCDATETIME() AS DATE)")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Goals", x => x.GoalId);
                table.UniqueConstraint("UQ_Goals_User_Type", x => new { x.UserId, x.GoalType });
                table.CheckConstraint("CK_Goals_GoalType", "[GoalType] IN ('Daily','Weekly')");
                table.CheckConstraint("CK_Goals_TargetTasks", "[TargetTasks] > 0");
                table.ForeignKey(
                    name: "FK_Goals_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "LibraryItems",
            columns: table => new
            {
                ItemId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                ItemName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                FilePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                FileType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                FileSize = table.Column<long>(type: "bigint", nullable: false),
                UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LibraryItems", x => x.ItemId);
                table.ForeignKey(
                    name: "FK_LibraryItems_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Notifications",
            columns: table => new
            {
                NotificationId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                NotifType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Message = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                ReferenceId = table.Column<int>(type: "int", nullable: true),
                IsRead = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                IsEmailed = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Notifications", x => x.NotificationId);
                table.CheckConstraint("CK_Notifications_NotifType", "[NotifType] IN ('SessionStarted','JoinRequest','RequestAccepted','RequestRejected','Announcement')");
                table.ForeignKey(
                    name: "FK_Notifications_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Tasks",
            columns: table => new
            {
                TaskId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Priority = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: false),
                DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                IsDone = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Tasks", x => x.TaskId);
                table.CheckConstraint("CK_Tasks_Priority", "[Priority] IN ('High','Medium','Low')");
                table.ForeignKey(
                    name: "FK_Tasks_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Teams",
            columns: table => new
            {
                TeamId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                TeamName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                OwnerId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                StudyMode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                JoinToken = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                AccessMode = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: false, defaultValueSql: "'Closed'"),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Teams", x => x.TeamId);
                table.UniqueConstraint("UQ_Teams_Name", x => x.TeamName);
                table.UniqueConstraint("UQ_Teams_Token", x => x.JoinToken);
                table.CheckConstraint("CK_Teams_AccessMode", "[AccessMode] IN ('Open','Closed')");
                table.CheckConstraint("CK_Teams_StudyMode", "[StudyMode] IN ('Pomodoro','Normal')");
                table.ForeignKey(
                    name: "FK_Teams_Users_OwnerId",
                    column: x => x.OwnerId,
                    principalTable: "Users",
                    principalColumn: "UserId");
            });

        migrationBuilder.CreateTable(
            name: "UserTokens",
            columns: table => new
            {
                TokenId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                TokenHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                TokenType = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                IsUsed = table.Column<bool>(type: "bit", nullable: false, defaultValue: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserTokens", x => x.TokenId);
                table.CheckConstraint("CK_UserTokens_TokenType", "[TokenType] IN ('Verify','Reset')");
                table.ForeignKey(
                    name: "FK_UserTokens_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "FocusSessions",
            columns: table => new
            {
                SessionId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                StartedBy = table.Column<string>(type: "nvarchar(450)", nullable: false),
                TeamId = table.Column<int>(type: "int", nullable: true),
                TimerMode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                FocusMinutes = table.Column<int>(type: "int", nullable: false, defaultValue: 25),
                BreakMinutes = table.Column<int>(type: "int", nullable: false, defaultValue: 5),
                LongBreakMinutes = table.Column<int>(type: "int", nullable: false, defaultValue: 15),
                Status = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false, defaultValueSql: "'Active'"),
                CurrentPhase = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false, defaultValueSql: "'Focus'"),
                PhaseStartedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                CompletedFocusCycles = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                IsPaused = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                PausedElapsedSeconds = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                HostUserId = table.Column<string>(type: "nvarchar(450)", nullable: true),
                StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                EndedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_FocusSessions", x => x.SessionId);
                table.CheckConstraint("CK_FocusSessions_CurrentPhase", "[CurrentPhase] IN ('Focus','Break','LongBreak')");
                table.CheckConstraint("CK_FocusSessions_Status", "[Status] IN ('Active','Closed')");
                table.CheckConstraint("CK_FocusSessions_TimerMode", "[TimerMode] IN ('Pomodoro','Normal')");
                table.ForeignKey(
                    name: "FK_FocusSessions_Teams_TeamId",
                    column: x => x.TeamId,
                    principalTable: "Teams",
                    principalColumn: "TeamId",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_FocusSessions_Users_HostUserId",
                    column: x => x.HostUserId,
                    principalTable: "Users",
                    principalColumn: "UserId");
                table.ForeignKey(
                    name: "FK_FocusSessions_Users_StartedBy",
                    column: x => x.StartedBy,
                    principalTable: "Users",
                    principalColumn: "UserId");
            });

        migrationBuilder.CreateTable(
            name: "TeamInvitations",
            columns: table => new
            {
                InvitationId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                TeamId = table.Column<int>(type: "int", nullable: false),
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                Source = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: false),
                Status = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false, defaultValueSql: "'Pending'"),
                RequestedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                RespondedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TeamInvitations", x => x.InvitationId);
                table.CheckConstraint("CK_TeamInvitations_Source", "[Source] IN ('Search','Link')");
                table.CheckConstraint("CK_TeamInvitations_Status", "[Status] IN ('Pending','Accepted','Rejected')");
                table.ForeignKey(
                    name: "FK_TeamInvitations_Teams_TeamId",
                    column: x => x.TeamId,
                    principalTable: "Teams",
                    principalColumn: "TeamId",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_TeamInvitations_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "UserId");
            });

        migrationBuilder.CreateTable(
            name: "TeamMembers",
            columns: table => new
            {
                TeamMemberId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                TeamId = table.Column<int>(type: "int", nullable: false),
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                Role = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: false),
                JoinedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                TotalCompleted = table.Column<int>(type: "int", nullable: false, defaultValue: 0)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TeamMembers", x => x.TeamMemberId);
                table.UniqueConstraint("UQ_TeamMembers", x => new { x.TeamId, x.UserId });
                table.CheckConstraint("CK_TeamMembers_Role", "[Role] IN ('Owner','Member')");
                table.ForeignKey(
                    name: "FK_TeamMembers_Teams_TeamId",
                    column: x => x.TeamId,
                    principalTable: "Teams",
                    principalColumn: "TeamId",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_TeamMembers_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "UserId");
            });

        migrationBuilder.CreateTable(
            name: "TeamMessages",
            columns: table => new
            {
                MessageId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                TeamId = table.Column<int>(type: "int", nullable: false),
                SenderId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                Content = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                SentAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TeamMessages", x => x.MessageId);
                table.ForeignKey(
                    name: "FK_TeamMessages_Teams_TeamId",
                    column: x => x.TeamId,
                    principalTable: "Teams",
                    principalColumn: "TeamId",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_TeamMessages_Users_SenderId",
                    column: x => x.SenderId,
                    principalTable: "Users",
                    principalColumn: "UserId");
            });

        migrationBuilder.CreateTable(
            name: "TeamTasks",
            columns: table => new
            {
                TeamTaskId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                TeamId = table.Column<int>(type: "int", nullable: false),
                Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Priority = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: false),
                IsDone = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TeamTasks", x => x.TeamTaskId);
                table.CheckConstraint("CK_TeamTasks_Priority", "[Priority] IN ('High','Medium','Low')");
                table.ForeignKey(
                    name: "FK_TeamTasks_Teams_TeamId",
                    column: x => x.TeamId,
                    principalTable: "Teams",
                    principalColumn: "TeamId",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "SessionParticipants",
            columns: table => new
            {
                ParticipantId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                SessionId = table.Column<int>(type: "int", nullable: false),
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                JoinedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                LeftAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                TasksCompleted = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                SessionRank = table.Column<int>(type: "int", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SessionParticipants", x => x.ParticipantId);
                table.UniqueConstraint("UQ_SessionParticipants", x => new { x.SessionId, x.UserId });
                table.ForeignKey(
                    name: "FK_SessionParticipants_FocusSessions_SessionId",
                    column: x => x.SessionId,
                    principalTable: "FocusSessions",
                    principalColumn: "SessionId",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_SessionParticipants_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "UserId");
            });

        migrationBuilder.CreateTable(
            name: "SessionTasks",
            columns: table => new
            {
                ParticipantId = table.Column<int>(type: "int", nullable: false),
                TaskId = table.Column<int>(type: "int", nullable: false),
                IsChecked = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                CheckedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SessionTasks", x => new { x.ParticipantId, x.TaskId });
                table.ForeignKey(
                    name: "FK_SessionTasks_SessionParticipants_ParticipantId",
                    column: x => x.ParticipantId,
                    principalTable: "SessionParticipants",
                    principalColumn: "ParticipantId",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_SessionTasks_Tasks_TaskId",
                    column: x => x.TaskId,
                    principalTable: "Tasks",
                    principalColumn: "TaskId");
            });

        migrationBuilder.CreateIndex(
            name: "IX_AuditLogs_Action",
            table: "AuditLogs",
            column: "Action");

        migrationBuilder.CreateIndex(
            name: "IX_AuditLogs_Admin",
            table: "AuditLogs",
            column: "AdminUserId");

        migrationBuilder.CreateIndex(
            name: "IX_AuditLogs_CreatedAt",
            table: "AuditLogs",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_AuditLogs_Target",
            table: "AuditLogs",
            columns: new[] { "TargetType", "TargetId" });

        migrationBuilder.CreateIndex(
            name: "IX_AuthEvents_CreatedAt",
            table: "AuthEvents",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_AuthEvents_EventType",
            table: "AuthEvents",
            column: "EventType");

        migrationBuilder.CreateIndex(
            name: "IX_AuthEvents_Provider",
            table: "AuthEvents",
            column: "Provider");

        migrationBuilder.CreateIndex(
            name: "IX_EmailLogs_CreatedAt",
            table: "EmailLogs",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_EmailLogs_Status",
            table: "EmailLogs",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_ExternalLogins_UserId",
            table: "ExternalLogins",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "UQ_ExternalLogins_Provider_Key",
            table: "ExternalLogins",
            columns: new[] { "Provider", "ProviderKey" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_FocusSessions_HostUserId",
            table: "FocusSessions",
            column: "HostUserId");

        migrationBuilder.CreateIndex(
            name: "IX_FocusSessions_StartedBy",
            table: "FocusSessions",
            column: "StartedBy");

        migrationBuilder.CreateIndex(
            name: "UX_FocusSessions_OneActivePerTeam",
            table: "FocusSessions",
            column: "TeamId",
            unique: true,
            filter: "[Status] = 'Active' AND [TeamId] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_Library_User",
            table: "LibraryItems",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_Notifications_User",
            table: "Notifications",
            columns: new[] { "UserId", "IsRead" });

        migrationBuilder.CreateIndex(
            name: "IX_Reports_CreatedAt",
            table: "Reports",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_Reports_Status",
            table: "Reports",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_Reports_Target",
            table: "Reports",
            columns: new[] { "TargetType", "TargetId" });

        migrationBuilder.CreateIndex(
            name: "IX_SessionParticipants_UserId",
            table: "SessionParticipants",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_SessionTasks_TaskId",
            table: "SessionTasks",
            column: "TaskId");

        migrationBuilder.CreateIndex(
            name: "IX_Tasks_User_Completed",
            table: "Tasks",
            columns: new[] { "UserId", "CompletedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Tasks_User_Due",
            table: "Tasks",
            columns: new[] { "UserId", "DueDate" });

        migrationBuilder.CreateIndex(
            name: "IX_TeamInvitations_UserId",
            table: "TeamInvitations",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "UX_TeamInvitations_Pending",
            table: "TeamInvitations",
            columns: new[] { "TeamId", "UserId" },
            unique: true,
            filter: "[Status] = 'Pending'");

        migrationBuilder.CreateIndex(
            name: "IX_TeamMembers_User",
            table: "TeamMembers",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_TeamMessages_SenderId",
            table: "TeamMessages",
            column: "SenderId");

        migrationBuilder.CreateIndex(
            name: "IX_TeamMessages_Team_Sent",
            table: "TeamMessages",
            columns: new[] { "TeamId", "SentAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Teams_OwnerId",
            table: "Teams",
            column: "OwnerId");

        migrationBuilder.CreateIndex(
            name: "IX_TeamTasks_TeamId",
            table: "TeamTasks",
            column: "TeamId");

        migrationBuilder.CreateIndex(
            name: "IX_Users_IsActive",
            table: "Users",
            column: "IsActive");

        migrationBuilder.CreateIndex(
            name: "IX_Users_Role",
            table: "Users",
            column: "Role");

        migrationBuilder.CreateIndex(
            name: "IX_UserTokens_Hash",
            table: "UserTokens",
            column: "TokenHash");

        migrationBuilder.CreateIndex(
            name: "IX_UserTokens_UserId",
            table: "UserTokens",
            column: "UserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AuditLogs");

        migrationBuilder.DropTable(
            name: "AuthEvents");

        migrationBuilder.DropTable(
            name: "EmailLogs");

        migrationBuilder.DropTable(
            name: "ExternalLogins");

        migrationBuilder.DropTable(
            name: "Goals");

        migrationBuilder.DropTable(
            name: "LibraryItems");

        migrationBuilder.DropTable(
            name: "Notifications");

        migrationBuilder.DropTable(
            name: "Reports");

        migrationBuilder.DropTable(
            name: "SessionTasks");

        migrationBuilder.DropTable(
            name: "TeamInvitations");

        migrationBuilder.DropTable(
            name: "TeamMembers");

        migrationBuilder.DropTable(
            name: "TeamMessages");

        migrationBuilder.DropTable(
            name: "TeamTasks");

        migrationBuilder.DropTable(
            name: "UserTokens");

        migrationBuilder.DropTable(
            name: "SessionParticipants");

        migrationBuilder.DropTable(
            name: "Tasks");

        migrationBuilder.DropTable(
            name: "FocusSessions");

        migrationBuilder.DropTable(
            name: "Teams");

        migrationBuilder.DropTable(
            name: "Users");
    }
}
