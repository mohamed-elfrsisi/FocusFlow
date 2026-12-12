using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FocusFlow.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddChatAttachments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AttachmentKind",
                table: "TeamMessages",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AttachmentName",
                table: "TeamMessages",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AttachmentUrl",
                table: "TeamMessages",
                type: "nvarchar(400)",
                maxLength: 400,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AttachmentKind",
                table: "DirectMessages",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AttachmentName",
                table: "DirectMessages",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AttachmentUrl",
                table: "DirectMessages",
                type: "nvarchar(400)",
                maxLength: 400,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AttachmentKind",
                table: "ChannelMessages",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AttachmentName",
                table: "ChannelMessages",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AttachmentUrl",
                table: "ChannelMessages",
                type: "nvarchar(400)",
                maxLength: 400,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AttachmentKind",
                table: "TeamMessages");

            migrationBuilder.DropColumn(
                name: "AttachmentName",
                table: "TeamMessages");

            migrationBuilder.DropColumn(
                name: "AttachmentUrl",
                table: "TeamMessages");

            migrationBuilder.DropColumn(
                name: "AttachmentKind",
                table: "DirectMessages");

            migrationBuilder.DropColumn(
                name: "AttachmentName",
                table: "DirectMessages");

            migrationBuilder.DropColumn(
                name: "AttachmentUrl",
                table: "DirectMessages");

            migrationBuilder.DropColumn(
                name: "AttachmentKind",
                table: "ChannelMessages");

            migrationBuilder.DropColumn(
                name: "AttachmentName",
                table: "ChannelMessages");

            migrationBuilder.DropColumn(
                name: "AttachmentUrl",
                table: "ChannelMessages");
        }
    }
}
