using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace api.data.Migrations
{
    /// <summary>
    /// Søgeindekset for dokumenternes afsnit: FTS5-tabellen DocumentChunkSearch og triggere, der holder den ved lige.
    /// Bevidst afvigelse fra dbcontext.md regel 9 (api/.claude/CLAUDE.md): EF Core kan ikke modellere FTS5-tabeller, så migrationen
    /// er genereret tom med dotnet ef migrations add og udfyldt i hånden. ChunkId, FileId og UserId er UNINDEXED, fordi en FTS5-tabel
    /// med eksternt indhold kræver en fast heltals-rowid, og DocumentChunks har en Guid som nøgle (rowid kan skifte ved VACUUM).
    /// Filens navn er med i indekset, så en fil kan findes på sit navn, og det opdateres, når filen omdøbes.
    /// unicode61 med remove_diacritics 0, så å ikke bliver til a.
    /// </summary>
    public partial class AddDocumentChunkSearch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE VIRTUAL TABLE "DocumentChunkSearch" USING fts5(
                    "ChunkId" UNINDEXED,
                    "FileId" UNINDEXED,
                    "UserId" UNINDEXED,
                    "FileName",
                    "Heading",
                    "Content",
                    tokenize = 'unicode61 remove_diacritics 0'
                );
                """);

            migrationBuilder.Sql("""
                CREATE TRIGGER "DocumentChunks_SearchInsert" AFTER INSERT ON "DocumentChunks" BEGIN
                    INSERT INTO "DocumentChunkSearch" ("ChunkId", "FileId", "UserId", "FileName", "Heading", "Content")
                    VALUES (new."Id", new."DocumentFileId", new."UserId",
                        coalesce((SELECT "Name" FROM "DocumentFiles" WHERE "Id" = new."DocumentFileId"), ''), coalesce(new."Heading", ''), new."Content");
                END;
                """);

            migrationBuilder.Sql("""
                CREATE TRIGGER "DocumentChunks_SearchDelete" AFTER DELETE ON "DocumentChunks" BEGIN
                    DELETE FROM "DocumentChunkSearch" WHERE "ChunkId" = old."Id";
                END;
                """);

            migrationBuilder.Sql("""
                CREATE TRIGGER "DocumentChunks_SearchUpdate" AFTER UPDATE ON "DocumentChunks" BEGIN
                    DELETE FROM "DocumentChunkSearch" WHERE "ChunkId" = old."Id";
                    INSERT INTO "DocumentChunkSearch" ("ChunkId", "FileId", "UserId", "FileName", "Heading", "Content")
                    VALUES (new."Id", new."DocumentFileId", new."UserId",
                        coalesce((SELECT "Name" FROM "DocumentFiles" WHERE "Id" = new."DocumentFileId"), ''), coalesce(new."Heading", ''), new."Content");
                END;
                """);

            migrationBuilder.Sql("""
                CREATE TRIGGER "DocumentFiles_SearchRename" AFTER UPDATE OF "Name" ON "DocumentFiles" BEGIN
                    UPDATE "DocumentChunkSearch" SET "FileName" = new."Name" WHERE "FileId" = new."Id";
                END;
                """);

            // Afsnit, der fandtes før migrationen (ingen i praksis), kommer også med i indekset.
            migrationBuilder.Sql("""
                INSERT INTO "DocumentChunkSearch" ("ChunkId", "FileId", "UserId", "FileName", "Heading", "Content")
                SELECT c."Id", c."DocumentFileId", c."UserId", coalesce(f."Name", ''), coalesce(c."Heading", ''), c."Content"
                FROM "DocumentChunks" AS c LEFT JOIN "DocumentFiles" AS f ON f."Id" = c."DocumentFileId";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""DROP TRIGGER IF EXISTS "DocumentFiles_SearchRename";""");
            migrationBuilder.Sql("""DROP TRIGGER IF EXISTS "DocumentChunks_SearchUpdate";""");
            migrationBuilder.Sql("""DROP TRIGGER IF EXISTS "DocumentChunks_SearchDelete";""");
            migrationBuilder.Sql("""DROP TRIGGER IF EXISTS "DocumentChunks_SearchInsert";""");
            migrationBuilder.Sql("""DROP TABLE IF EXISTS "DocumentChunkSearch";""");
        }
    }
}
