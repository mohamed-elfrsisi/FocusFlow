using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FocusFlow.DAL.Migrations;

/// <inheritdoc />
public partial class _20261204053731_AddAudienceAnalytics : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "PageVisits",
            columns: table => new
            {
                PageVisitId = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                Path = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                IpHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                CountryCode = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: true),
                CountryName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                Region = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                City = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                DeviceType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                Browser = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                Referrer = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                VisitedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PageVisits", x => x.PageVisitId);
                table.ForeignKey(
                    name: "FK_PageVisits_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateIndex(
            name: "IX_PageVisits_CountryCode",
            table: "PageVisits",
            column: "CountryCode");

        migrationBuilder.CreateIndex(
            name: "IX_PageVisits_IpHash",
            table: "PageVisits",
            column: "IpHash");

        migrationBuilder.CreateIndex(
            name: "IX_PageVisits_UserId",
            table: "PageVisits",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_PageVisits_VisitedAt",
            table: "PageVisits",
            column: "VisitedAt");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "PageVisits");
    }
}
