using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace api.data.Migrations
{
    /// <inheritdoc />
    public partial class AddLiveSuggestions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LiveSuggestionMinutes",
                table: "UserSettings",
                type: "INTEGER",
                nullable: false,
                defaultValue: 2);

            migrationBuilder.AddColumn<string>(
                name: "LiveStatus",
                table: "TaskItems",
                type: "TEXT",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LiveExtractedAt",
                table: "MeetingReports",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "LiveExtractedMs",
                table: "MeetingReports",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<string>(
                name: "LiveStatus",
                table: "MeetingReportItems",
                type: "TEXT",
                maxLength: 20,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LiveSuggestionMinutes",
                table: "UserSettings");

            migrationBuilder.DropColumn(
                name: "LiveStatus",
                table: "TaskItems");

            migrationBuilder.DropColumn(
                name: "LiveExtractedAt",
                table: "MeetingReports");

            migrationBuilder.DropColumn(
                name: "LiveExtractedMs",
                table: "MeetingReports");

            migrationBuilder.DropColumn(
                name: "LiveStatus",
                table: "MeetingReportItems");
        }
    }
}
