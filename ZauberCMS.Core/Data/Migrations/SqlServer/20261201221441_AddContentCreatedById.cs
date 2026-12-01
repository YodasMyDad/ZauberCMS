using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ZauberCMS.Core.Data.Migrations.SqlServer;

/// <inheritdoc />
internal partial class _20261201221441_AddContentCreatedById : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "CreatedById",
            table: "ZauberContent",
            type: "uniqueidentifier",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_ZauberContent_CreatedById",
            table: "ZauberContent",
            column: "CreatedById");

        migrationBuilder.AddForeignKey(
            name: "FK_ZauberContent_ZauberUsers_CreatedById",
            table: "ZauberContent",
            column: "CreatedById",
            principalTable: "ZauberUsers",
            principalColumn: "Id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_ZauberContent_ZauberUsers_CreatedById",
            table: "ZauberContent");

        migrationBuilder.DropIndex(
            name: "IX_ZauberContent_CreatedById",
            table: "ZauberContent");

        migrationBuilder.DropColumn(
            name: "CreatedById",
            table: "ZauberContent");
    }
}
