using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FocusFlow.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddTaskQuadrant : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Quadrant",
                table: "Tasks",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Quadrant",
                table: "Tasks");
        }
    }
}
