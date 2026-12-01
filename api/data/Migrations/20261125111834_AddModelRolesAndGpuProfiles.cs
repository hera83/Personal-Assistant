using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace api.data.Migrations
{
    /// <inheritdoc />
    public partial class AddModelRolesAndGpuProfiles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "KvCacheType",
                table: "AiServers",
                type: "TEXT",
                maxLength: 10,
                nullable: false,
                defaultValue: "f16");

            migrationBuilder.AddColumn<int>(
                name: "ParallelRequests",
                table: "AiServers",
                type: "INTEGER",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<long>(
                name: "ReservedVramBytes",
                table: "AiServers",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<int>(
                name: "SafetyMarginPercent",
                table: "AiServers",
                type: "INTEGER",
                nullable: false,
                defaultValue: 10);

            migrationBuilder.AddColumn<string>(
                name: "KvLayoutJson",
                table: "AiServerModels",
                type: "TEXT",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ManualKvBytesPerToken",
                table: "AiServerModels",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "MeasuredAt",
                table: "AiServerModels",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MeasuredContextLength",
                table: "AiServerModels",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "MeasuredVramBytes",
                table: "AiServerModels",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AiServerGpus",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    AiServerId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    VramBytes = table.Column<long>(type: "INTEGER", nullable: false),
                    SortOrder = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiServerGpus", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AiServerGpus_AiServers_AiServerId",
                        column: x => x.AiServerId,
                        principalTable: "AiServers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ModelRoles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Role = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    AiServerModelId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ContextLength = table.Column<int>(type: "INTEGER", nullable: false),
                    KeepAlive = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ModelRoles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ModelRoles_AiServerModels_AiServerModelId",
                        column: x => x.AiServerModelId,
                        principalTable: "AiServerModels",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AiServerGpus_AiServerId_SortOrder",
                table: "AiServerGpus",
                columns: new[] { "AiServerId", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_ModelRoles_AiServerModelId",
                table: "ModelRoles",
                column: "AiServerModelId");

            migrationBuilder.CreateIndex(
                name: "IX_ModelRoles_Role",
                table: "ModelRoles",
                column: "Role",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AiServerGpus");

            migrationBuilder.DropTable(
                name: "ModelRoles");

            migrationBuilder.DropColumn(
                name: "KvCacheType",
                table: "AiServers");

            migrationBuilder.DropColumn(
                name: "ParallelRequests",
                table: "AiServers");

            migrationBuilder.DropColumn(
                name: "ReservedVramBytes",
                table: "AiServers");

            migrationBuilder.DropColumn(
                name: "SafetyMarginPercent",
                table: "AiServers");

            migrationBuilder.DropColumn(
                name: "KvLayoutJson",
                table: "AiServerModels");

            migrationBuilder.DropColumn(
                name: "ManualKvBytesPerToken",
                table: "AiServerModels");

            migrationBuilder.DropColumn(
                name: "MeasuredAt",
                table: "AiServerModels");

            migrationBuilder.DropColumn(
                name: "MeasuredContextLength",
                table: "AiServerModels");

            migrationBuilder.DropColumn(
                name: "MeasuredVramBytes",
                table: "AiServerModels");
        }
    }
}
