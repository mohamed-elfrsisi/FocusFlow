using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FocusFlow.DAL.Migrations;

/// <inheritdoc />
public partial class _20261206055334_AddNicknameAndCommunity : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_Notifications_NotifType",
            table: "Notifications");

        migrationBuilder.AddColumn<string>(
            name: "Nickname",
            table: "Users",
            type: "nvarchar(32)",
            maxLength: 32,
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "MutedUntil",
            table: "TeamMembers",
            type: "datetime2",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "ChannelCategories",
            columns: table => new
            {
                CategoryId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                TeamId = table.Column<int>(type: "int", nullable: false),
                Name = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                Position = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ChannelCategories", x => x.CategoryId);
                table.ForeignKey(
                    name: "FK_ChannelCategories_Teams_TeamId",
                    column: x => x.TeamId,
                    principalTable: "Teams",
                    principalColumn: "TeamId",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "DirectConversations",
            columns: table => new
            {
                ConversationId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserLowId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                UserHighId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                LastMessageAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DirectConversations", x => x.ConversationId);
                table.ForeignKey(
                    name: "FK_DirectConversations_Users_UserHighId",
                    column: x => x.UserHighId,
                    principalTable: "Users",
                    principalColumn: "UserId");
                table.ForeignKey(
                    name: "FK_DirectConversations_Users_UserLowId",
                    column: x => x.UserLowId,
                    principalTable: "Users",
                    principalColumn: "UserId");
            });

        migrationBuilder.CreateTable(
            name: "Friendships",
            columns: table => new
            {
                FriendshipId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                RequesterId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                AddresseeId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Status = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                RespondedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Friendships", x => x.FriendshipId);
                table.CheckConstraint("CK_Friendships_Status", "[Status] IN ('Pending','Accepted','Declined')");
                table.ForeignKey(
                    name: "FK_Friendships_Users_AddresseeId",
                    column: x => x.AddresseeId,
                    principalTable: "Users",
                    principalColumn: "UserId");
                table.ForeignKey(
                    name: "FK_Friendships_Users_RequesterId",
                    column: x => x.RequesterId,
                    principalTable: "Users",
                    principalColumn: "UserId");
            });

        migrationBuilder.CreateTable(
            name: "PlatformSettings",
            columns: table => new
            {
                PlatformSettingId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Key = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Value = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PlatformSettings", x => x.PlatformSettingId);
            });

        migrationBuilder.CreateTable(
            name: "SpamIncidents",
            columns: table => new
            {
                IncidentId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                TeamId = table.Column<int>(type: "int", nullable: false),
                ChannelId = table.Column<int>(type: "int", nullable: true),
                UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Reason = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Action = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                ContentSample = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SpamIncidents", x => x.IncidentId);
                table.ForeignKey(
                    name: "FK_SpamIncidents_Teams_TeamId",
                    column: x => x.TeamId,
                    principalTable: "Teams",
                    principalColumn: "TeamId",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_SpamIncidents_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "UserId");
            });

        migrationBuilder.CreateTable(
            name: "TeamChannels",
            columns: table => new
            {
                ChannelId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                TeamId = table.Column<int>(type: "int", nullable: false),
                CategoryId = table.Column<int>(type: "int", nullable: true),
                Name = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                Topic = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                Type = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                Position = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                CreatedById = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TeamChannels", x => x.ChannelId);
                table.CheckConstraint("CK_TeamChannels_Type", "[Type] IN ('Text','Voice')");
                table.ForeignKey(
                    name: "FK_TeamChannels_ChannelCategories_CategoryId",
                    column: x => x.CategoryId,
                    principalTable: "ChannelCategories",
                    principalColumn: "CategoryId");
                table.ForeignKey(
                    name: "FK_TeamChannels_Teams_TeamId",
                    column: x => x.TeamId,
                    principalTable: "Teams",
                    principalColumn: "TeamId",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "DirectMessages",
            columns: table => new
            {
                DirectMessageId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ConversationId = table.Column<int>(type: "int", nullable: false),
                SenderId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Content = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                SentAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                ReadAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DirectMessages", x => x.DirectMessageId);
                table.ForeignKey(
                    name: "FK_DirectMessages_DirectConversations_ConversationId",
                    column: x => x.ConversationId,
                    principalTable: "DirectConversations",
                    principalColumn: "ConversationId",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_DirectMessages_Users_SenderId",
                    column: x => x.SenderId,
                    principalTable: "Users",
                    principalColumn: "UserId");
            });

        migrationBuilder.CreateTable(
            name: "ChannelThreads",
            columns: table => new
            {
                ThreadId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ChannelId = table.Column<int>(type: "int", nullable: false),
                RootMessageId = table.Column<int>(type: "int", nullable: false),
                Title = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                CreatedById = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                LastActivityAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                IsArchived = table.Column<bool>(type: "bit", nullable: false, defaultValue: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ChannelThreads", x => x.ThreadId);
                table.ForeignKey(
                    name: "FK_ChannelThreads_TeamChannels_ChannelId",
                    column: x => x.ChannelId,
                    principalTable: "TeamChannels",
                    principalColumn: "ChannelId",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ChannelThreads_Users_CreatedById",
                    column: x => x.CreatedById,
                    principalTable: "Users",
                    principalColumn: "UserId");
            });

        migrationBuilder.CreateTable(
            name: "ChannelMessages",
            columns: table => new
            {
                MessageId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ChannelId = table.Column<int>(type: "int", nullable: false),
                ThreadId = table.Column<int>(type: "int", nullable: true),
                SenderId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Content = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                EditedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ChannelMessages", x => x.MessageId);
                table.ForeignKey(
                    name: "FK_ChannelMessages_ChannelThreads_ThreadId",
                    column: x => x.ThreadId,
                    principalTable: "ChannelThreads",
                    principalColumn: "ThreadId");
                table.ForeignKey(
                    name: "FK_ChannelMessages_TeamChannels_ChannelId",
                    column: x => x.ChannelId,
                    principalTable: "TeamChannels",
                    principalColumn: "ChannelId",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ChannelMessages_Users_SenderId",
                    column: x => x.SenderId,
                    principalTable: "Users",
                    principalColumn: "UserId");
            });

        migrationBuilder.CreateTable(
            name: "MessageReactions",
            columns: table => new
            {
                ReactionId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                MessageId = table.Column<int>(type: "int", nullable: false),
                UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Emoji = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MessageReactions", x => x.ReactionId);
                table.ForeignKey(
                    name: "FK_MessageReactions_ChannelMessages_MessageId",
                    column: x => x.MessageId,
                    principalTable: "ChannelMessages",
                    principalColumn: "MessageId",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_MessageReactions_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "UserId");
            });

        migrationBuilder.CreateIndex(
            name: "UX_Users_Nickname",
            table: "Users",
            column: "Nickname",
            unique: true,
            filter: "[Nickname] IS NOT NULL");

        migrationBuilder.AddCheckConstraint(
            name: "CK_Notifications_NotifType",
            table: "Notifications",
            sql: "[NotifType] IN ('SessionStarted','JoinRequest','RequestAccepted','RequestRejected','Announcement','Mention','ThreadReply','DirectMessage','FriendRequest','FriendAccepted','SpamMuted')");

        migrationBuilder.CreateIndex(
            name: "IX_ChannelCategories_Team_Position",
            table: "ChannelCategories",
            columns: new[] { "TeamId", "Position" });

        migrationBuilder.CreateIndex(
            name: "IX_ChannelMessages_Channel_Thread_Id",
            table: "ChannelMessages",
            columns: new[] { "ChannelId", "ThreadId", "MessageId" });

        migrationBuilder.CreateIndex(
            name: "IX_ChannelMessages_Sender_Created",
            table: "ChannelMessages",
            columns: new[] { "SenderId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_ChannelMessages_ThreadId",
            table: "ChannelMessages",
            column: "ThreadId");

        migrationBuilder.CreateIndex(
            name: "IX_ChannelThreads_Channel_Activity",
            table: "ChannelThreads",
            columns: new[] { "ChannelId", "LastActivityAt" });

        migrationBuilder.CreateIndex(
            name: "IX_ChannelThreads_CreatedById",
            table: "ChannelThreads",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "UX_ChannelThreads_RootMessage",
            table: "ChannelThreads",
            column: "RootMessageId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_DirectConversations_High",
            table: "DirectConversations",
            column: "UserHighId");

        migrationBuilder.CreateIndex(
            name: "UX_DirectConversations_Pair",
            table: "DirectConversations",
            columns: new[] { "UserLowId", "UserHighId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_DirectMessages_Conversation_Id",
            table: "DirectMessages",
            columns: new[] { "ConversationId", "DirectMessageId" });

        migrationBuilder.CreateIndex(
            name: "IX_DirectMessages_Sender_Sent",
            table: "DirectMessages",
            columns: new[] { "SenderId", "SentAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Friendships_Addressee",
            table: "Friendships",
            column: "AddresseeId");

        migrationBuilder.CreateIndex(
            name: "UX_Friendships_Pair",
            table: "Friendships",
            columns: new[] { "RequesterId", "AddresseeId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_MessageReactions_UserId",
            table: "MessageReactions",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "UX_MessageReactions_Message_User_Emoji",
            table: "MessageReactions",
            columns: new[] { "MessageId", "UserId", "Emoji" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_PlatformSettings_Key",
            table: "PlatformSettings",
            column: "Key",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_SpamIncidents_Team_Created",
            table: "SpamIncidents",
            columns: new[] { "TeamId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_SpamIncidents_User_Team_Created",
            table: "SpamIncidents",
            columns: new[] { "UserId", "TeamId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_TeamChannels_CategoryId",
            table: "TeamChannels",
            column: "CategoryId");

        migrationBuilder.CreateIndex(
            name: "IX_TeamChannels_Team_Category_Position",
            table: "TeamChannels",
            columns: new[] { "TeamId", "CategoryId", "Position" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "DirectMessages");

        migrationBuilder.DropTable(
            name: "Friendships");

        migrationBuilder.DropTable(
            name: "MessageReactions");

        migrationBuilder.DropTable(
            name: "PlatformSettings");

        migrationBuilder.DropTable(
            name: "SpamIncidents");

        migrationBuilder.DropTable(
            name: "DirectConversations");

        migrationBuilder.DropTable(
            name: "ChannelMessages");

        migrationBuilder.DropTable(
            name: "ChannelThreads");

        migrationBuilder.DropTable(
            name: "TeamChannels");

        migrationBuilder.DropTable(
            name: "ChannelCategories");

        migrationBuilder.DropIndex(
            name: "UX_Users_Nickname",
            table: "Users");

        migrationBuilder.DropCheckConstraint(
            name: "CK_Notifications_NotifType",
            table: "Notifications");

        migrationBuilder.DropColumn(
            name: "Nickname",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "MutedUntil",
            table: "TeamMembers");

        migrationBuilder.AddCheckConstraint(
            name: "CK_Notifications_NotifType",
            table: "Notifications",
            sql: "[NotifType] IN ('SessionStarted','JoinRequest','RequestAccepted','RequestRejected','Announcement')");
    }
}
