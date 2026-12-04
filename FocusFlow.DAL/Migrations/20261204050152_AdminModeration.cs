using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FocusFlow.DAL.Migrations;

/// <inheritdoc />
public partial class _20261204050152_AdminModeration : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_Reports_Status",
            table: "Reports");

        migrationBuilder.AddColumn<bool>(
            name: "IsLocked",
            table: "Teams",
            type: "bit",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<bool>(
            name: "IsOwnerless",
            table: "Teams",
            type: "bit",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<string>(
            name: "LockReason",
            table: "Teams",
            type: "nvarchar(500)",
            maxLength: 500,
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "LockedAt",
            table: "Teams",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "TargetType",
            table: "Reports",
            type: "nvarchar(16)",
            maxLength: 16,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "nvarchar(32)",
            oldMaxLength: 32);

        migrationBuilder.AlterColumn<string>(
            name: "Status",
            table: "Reports",
            type: "nvarchar(16)",
            maxLength: 16,
            nullable: false,
            defaultValueSql: "'Pending'",
            oldClrType: typeof(string),
            oldType: "nvarchar(16)",
            oldMaxLength: 16,
            oldDefaultValueSql: "'Open'");

        migrationBuilder.AddColumn<string>(
            name: "AdminDecision",
            table: "Reports",
            type: "nvarchar(64)",
            maxLength: 64,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "AdminReason",
            table: "Reports",
            type: "nvarchar(2000)",
            maxLength: 2000,
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "MessageId",
            table: "Reports",
            type: "int",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ReportedUserId",
            table: "Reports",
            type: "nvarchar(450)",
            maxLength: 450,
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ReviewedAt",
            table: "Reports",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ReviewedByUserId",
            table: "Reports",
            type: "nvarchar(450)",
            maxLength: 450,
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "TeamId",
            table: "Reports",
            type: "int",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "MessageInspections",
            columns: table => new
            {
                MessageInspectionId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                AdminUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                ReportId = table.Column<int>(type: "int", nullable: true),
                MessageId = table.Column<int>(type: "int", nullable: false),
                ReviewReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                AccessedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MessageInspections", x => x.MessageInspectionId);
            });

        migrationBuilder.CreateTable(
            name: "ModerationCases",
            columns: table => new
            {
                ModerationCaseId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                TeamId = table.Column<int>(type: "int", nullable: true),
                ReportId = table.Column<int>(type: "int", nullable: true),
                Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false, defaultValueSql: "'Open'"),
                Summary = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                OpenedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                ClosedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ModerationCases", x => x.ModerationCaseId);
                table.CheckConstraint("CK_ModerationCases_Status", "[Status] IN ('Open','UnderReview','Resolved','Dismissed','Escalated')");
                table.ForeignKey(
                    name: "FK_ModerationCases_Reports_ReportId",
                    column: x => x.ReportId,
                    principalTable: "Reports",
                    principalColumn: "ReportId");
                table.ForeignKey(
                    name: "FK_ModerationCases_Teams_TeamId",
                    column: x => x.TeamId,
                    principalTable: "Teams",
                    principalColumn: "TeamId");
                table.ForeignKey(
                    name: "FK_ModerationCases_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "UserId");
            });

        migrationBuilder.CreateTable(
            name: "UserRestrictions",
            columns: table => new
            {
                UserRestrictionId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Type = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                Reason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                ReportId = table.Column<int>(type: "int", nullable: true),
                IssuedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                IssuedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                RevokedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserRestrictions", x => x.UserRestrictionId);
                table.CheckConstraint("CK_UserRestrictions_Type", "[Type] IN ('Suspension','Ban')");
                table.ForeignKey(
                    name: "FK_UserRestrictions_Reports_ReportId",
                    column: x => x.ReportId,
                    principalTable: "Reports",
                    principalColumn: "ReportId");
                table.ForeignKey(
                    name: "FK_UserRestrictions_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "UserId");
            });

        migrationBuilder.CreateTable(
            name: "UserWarnings",
            columns: table => new
            {
                UserWarningId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                ModerationCaseId = table.Column<int>(type: "int", nullable: false),
                WarningNumber = table.Column<int>(type: "int", nullable: false),
                ViolationType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                IsStrike = table.Column<bool>(type: "bit", nullable: false),
                Reason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                EvidenceReference = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                IssuedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                IssuedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false, defaultValueSql: "'Active'"),
                CancellationReason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                CancelledAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                ReportId = table.Column<int>(type: "int", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserWarnings", x => x.UserWarningId);
                table.CheckConstraint("CK_UserWarnings_Status", "[Status] IN ('Active','Cancelled','Reversed')");
                table.ForeignKey(
                    name: "FK_UserWarnings_ModerationCases_ModerationCaseId",
                    column: x => x.ModerationCaseId,
                    principalTable: "ModerationCases",
                    principalColumn: "ModerationCaseId");
                table.ForeignKey(
                    name: "FK_UserWarnings_Reports_ReportId",
                    column: x => x.ReportId,
                    principalTable: "Reports",
                    principalColumn: "ReportId");
                table.ForeignKey(
                    name: "FK_UserWarnings_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "UserId");
            });

        migrationBuilder.CreateTable(
            name: "ModerationAppeals",
            columns: table => new
            {
                ModerationAppealId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                UserWarningId = table.Column<int>(type: "int", nullable: true),
                UserRestrictionId = table.Column<int>(type: "int", nullable: true),
                Reason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false, defaultValueSql: "'Pending'"),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                ReviewedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                DecisionReason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ModerationAppeals", x => x.ModerationAppealId);
                table.CheckConstraint("CK_ModerationAppeals_Status", "[Status] IN ('Pending','UnderReview','Approved','Rejected')");
                table.ForeignKey(
                    name: "FK_ModerationAppeals_UserRestrictions_UserRestrictionId",
                    column: x => x.UserRestrictionId,
                    principalTable: "UserRestrictions",
                    principalColumn: "UserRestrictionId");
                table.ForeignKey(
                    name: "FK_ModerationAppeals_UserWarnings_UserWarningId",
                    column: x => x.UserWarningId,
                    principalTable: "UserWarnings",
                    principalColumn: "UserWarningId");
                table.ForeignKey(
                    name: "FK_ModerationAppeals_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "UserId");
            });

        migrationBuilder.CreateIndex(
            name: "IX_Reports_MessageId",
            table: "Reports",
            column: "MessageId");

        migrationBuilder.CreateIndex(
            name: "IX_Reports_ReportedUser",
            table: "Reports",
            column: "ReportedUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Reports_ReporterId",
            table: "Reports",
            column: "ReporterId");

        migrationBuilder.CreateIndex(
            name: "IX_Reports_Team",
            table: "Reports",
            column: "TeamId");

        migrationBuilder.AddCheckConstraint(
            name: "CK_Reports_Status",
            table: "Reports",
            sql: "[Status] IN ('Pending','UnderReview','Resolved','Dismissed','Escalated','Open')");

        migrationBuilder.CreateIndex(
            name: "IX_MessageInspections_AccessedAt",
            table: "MessageInspections",
            column: "AccessedAt");

        migrationBuilder.CreateIndex(
            name: "IX_MessageInspections_Admin",
            table: "MessageInspections",
            column: "AdminUserId");

        migrationBuilder.CreateIndex(
            name: "IX_MessageInspections_Report",
            table: "MessageInspections",
            column: "ReportId");

        migrationBuilder.CreateIndex(
            name: "IX_ModerationAppeals_Status",
            table: "ModerationAppeals",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_ModerationAppeals_User",
            table: "ModerationAppeals",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_ModerationAppeals_UserRestrictionId",
            table: "ModerationAppeals",
            column: "UserRestrictionId");

        migrationBuilder.CreateIndex(
            name: "IX_ModerationAppeals_UserWarningId",
            table: "ModerationAppeals",
            column: "UserWarningId");

        migrationBuilder.CreateIndex(
            name: "IX_ModerationCases_ReportId",
            table: "ModerationCases",
            column: "ReportId");

        migrationBuilder.CreateIndex(
            name: "IX_ModerationCases_Status",
            table: "ModerationCases",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_ModerationCases_TeamId",
            table: "ModerationCases",
            column: "TeamId");

        migrationBuilder.CreateIndex(
            name: "IX_ModerationCases_User",
            table: "ModerationCases",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_UserRestrictions_ReportId",
            table: "UserRestrictions",
            column: "ReportId");

        migrationBuilder.CreateIndex(
            name: "IX_UserRestrictions_TypeActive",
            table: "UserRestrictions",
            columns: new[] { "Type", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_UserRestrictions_User",
            table: "UserRestrictions",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_UserWarnings_Case",
            table: "UserWarnings",
            column: "ModerationCaseId");

        migrationBuilder.CreateIndex(
            name: "IX_UserWarnings_ReportId",
            table: "UserWarnings",
            column: "ReportId");

        migrationBuilder.CreateIndex(
            name: "IX_UserWarnings_Status",
            table: "UserWarnings",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_UserWarnings_User",
            table: "UserWarnings",
            column: "UserId");

        migrationBuilder.AddForeignKey(
            name: "FK_Reports_TeamMessages_MessageId",
            table: "Reports",
            column: "MessageId",
            principalTable: "TeamMessages",
            principalColumn: "MessageId");

        migrationBuilder.AddForeignKey(
            name: "FK_Reports_Teams_TeamId",
            table: "Reports",
            column: "TeamId",
            principalTable: "Teams",
            principalColumn: "TeamId");

        migrationBuilder.AddForeignKey(
            name: "FK_Reports_Users_ReportedUserId",
            table: "Reports",
            column: "ReportedUserId",
            principalTable: "Users",
            principalColumn: "UserId");

        migrationBuilder.AddForeignKey(
            name: "FK_Reports_Users_ReporterId",
            table: "Reports",
            column: "ReporterId",
            principalTable: "Users",
            principalColumn: "UserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Reports_TeamMessages_MessageId",
            table: "Reports");

        migrationBuilder.DropForeignKey(
            name: "FK_Reports_Teams_TeamId",
            table: "Reports");

        migrationBuilder.DropForeignKey(
            name: "FK_Reports_Users_ReportedUserId",
            table: "Reports");

        migrationBuilder.DropForeignKey(
            name: "FK_Reports_Users_ReporterId",
            table: "Reports");

        migrationBuilder.DropTable(
            name: "MessageInspections");

        migrationBuilder.DropTable(
            name: "ModerationAppeals");

        migrationBuilder.DropTable(
            name: "UserRestrictions");

        migrationBuilder.DropTable(
            name: "UserWarnings");

        migrationBuilder.DropTable(
            name: "ModerationCases");

        migrationBuilder.DropIndex(
            name: "IX_Reports_MessageId",
            table: "Reports");

        migrationBuilder.DropIndex(
            name: "IX_Reports_ReportedUser",
            table: "Reports");

        migrationBuilder.DropIndex(
            name: "IX_Reports_ReporterId",
            table: "Reports");

        migrationBuilder.DropIndex(
            name: "IX_Reports_Team",
            table: "Reports");

        migrationBuilder.DropCheckConstraint(
            name: "CK_Reports_Status",
            table: "Reports");

        migrationBuilder.DropColumn(
            name: "IsLocked",
            table: "Teams");

        migrationBuilder.DropColumn(
            name: "IsOwnerless",
            table: "Teams");

        migrationBuilder.DropColumn(
            name: "LockReason",
            table: "Teams");

        migrationBuilder.DropColumn(
            name: "LockedAt",
            table: "Teams");

        migrationBuilder.DropColumn(
            name: "AdminDecision",
            table: "Reports");

        migrationBuilder.DropColumn(
            name: "AdminReason",
            table: "Reports");

        migrationBuilder.DropColumn(
            name: "MessageId",
            table: "Reports");

        migrationBuilder.DropColumn(
            name: "ReportedUserId",
            table: "Reports");

        migrationBuilder.DropColumn(
            name: "ReviewedAt",
            table: "Reports");

        migrationBuilder.DropColumn(
            name: "ReviewedByUserId",
            table: "Reports");

        migrationBuilder.DropColumn(
            name: "TeamId",
            table: "Reports");

        migrationBuilder.AlterColumn<string>(
            name: "TargetType",
            table: "Reports",
            type: "nvarchar(32)",
            maxLength: 32,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "nvarchar(16)",
            oldMaxLength: 16);

        migrationBuilder.AlterColumn<string>(
            name: "Status",
            table: "Reports",
            type: "nvarchar(16)",
            maxLength: 16,
            nullable: false,
            defaultValueSql: "'Open'",
            oldClrType: typeof(string),
            oldType: "nvarchar(16)",
            oldMaxLength: 16,
            oldDefaultValueSql: "'Pending'");

        migrationBuilder.AddCheckConstraint(
            name: "CK_Reports_Status",
            table: "Reports",
            sql: "[Status] IN ('Open','Resolved','Dismissed')");
    }
}
