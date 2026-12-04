using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FocusFlow.DAL.Migrations;

/// <inheritdoc />
public partial class _20261203030221_AddAdminDashboard : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_Notifications_NotifType",
            table: "Notifications");

        migrationBuilder.AddColumn<DateTime>(
            name: "EmailVerifiedAt",
            table: "Users",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "IsActive",
            table: "Users",
            type: "bit",
            nullable: false,
            defaultValue: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "LastActiveAt",
            table: "Users",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "LastLoginAt",
            table: "Users",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Role",
            table: "Users",
            type: "nvarchar(10)",
            maxLength: 10,
            nullable: false,
            defaultValueSql: "'User'");

        migrationBuilder.CreateTable(
            name: "AuditLogs",
            columns: table => new
            {
                AuditLogId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                AdminUserId = table.Column<int>(type: "int", nullable: true),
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
                UserId = table.Column<int>(type: "int", nullable: true),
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
                ReporterId = table.Column<int>(type: "int", nullable: false),
                TargetType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                TargetId = table.Column<int>(type: "int", nullable: false),
                Reason = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Details = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false, defaultValueSql: "'Open'"),
                ResolutionNote = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                ResolvedByUserId = table.Column<int>(type: "int", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                ResolvedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Reports", x => x.ReportId);
                table.CheckConstraint("CK_Reports_Status", "[Status] IN ('Open','Resolved','Dismissed')");
            });

        migrationBuilder.CreateIndex(
            name: "IX_Users_IsActive",
            table: "Users",
            column: "IsActive");

        migrationBuilder.CreateIndex(
            name: "IX_Users_Role",
            table: "Users",
            column: "Role");

        migrationBuilder.AddCheckConstraint(
            name: "CK_Users_Role",
            table: "Users",
            sql: "[Role] IN ('User','Admin')");

        migrationBuilder.AddCheckConstraint(
            name: "CK_Notifications_NotifType",
            table: "Notifications",
            sql: "[NotifType] IN ('SessionStarted','JoinRequest','RequestAccepted','RequestRejected','Announcement')");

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
            name: "Reports");

        migrationBuilder.DropIndex(
            name: "IX_Users_IsActive",
            table: "Users");

        migrationBuilder.DropIndex(
            name: "IX_Users_Role",
            table: "Users");

        migrationBuilder.DropCheckConstraint(
            name: "CK_Users_Role",
            table: "Users");

        migrationBuilder.DropCheckConstraint(
            name: "CK_Notifications_NotifType",
            table: "Notifications");

        migrationBuilder.DropColumn(
            name: "EmailVerifiedAt",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "IsActive",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "LastActiveAt",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "LastLoginAt",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "Role",
            table: "Users");

        migrationBuilder.AddCheckConstraint(
            name: "CK_Notifications_NotifType",
            table: "Notifications",
            sql: "[NotifType] IN ('SessionStarted','JoinRequest','RequestAccepted','RequestRejected')");
    }
}
