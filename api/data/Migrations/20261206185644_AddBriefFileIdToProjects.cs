using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace api.data.Migrations
{
    /// <inheritdoc />
    public partial class AddBriefFileIdToProjects : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "BriefFileId",
                table: "Projects",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Projects_BriefFileId",
                table: "Projects",
                column: "BriefFileId");

            migrationBuilder.AddForeignKey(
                name: "FK_Projects_DocumentFiles_BriefFileId",
                table: "Projects",
                column: "BriefFileId",
                principalTable: "DocumentFiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Projects_DocumentFiles_BriefFileId",
                table: "Projects");

            migrationBuilder.DropIndex(
                name: "IX_Projects_BriefFileId",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "BriefFileId",
                table: "Projects");
        }
    }
}
