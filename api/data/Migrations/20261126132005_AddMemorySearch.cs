using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace api.data.Migrations
{
    /// <summary>
    /// Søgeindeksene til samtaler og hukommelse (step 13): FTS5-tabellerne ConversationMessageSearch (beskederne),
    /// ConversationSummarySearch (titel og resumé) og MemoryItemSearch (hukommelsen). Bevidst afvigelse fra dbcontext.md regel 9
    /// (api/.claude/CLAUDE.md): EF Core kan ikke modellere FTS5-tabeller, så migrationen er genereret tom og udfyldt i hånden.
    /// Id'erne er UNINDEXED som i AddDocumentChunkSearch, fordi tabellerne har en Guid som nøgle.
    /// Triggere holder indeksene ved lige, når der indsættes og rettes. Der er ingen triggere ved sletning: en trigger kører én gang pr.
    /// række og skal lede hele indekset igennem efter id'et, så sletning af al historik ville tage meget lang tid. Repositorierne sletter
    /// derfor selv i indekset med én sætning pr. samtale eller bruger (ConversationRepository og MemoryItemRepository).
    /// Eksisterende samtaler markeres som behandlet, så baggrundsjobbet ikke laver resuméer og forslag ud fra samtaler fra før hukommelsen.
    /// </summary>
    public partial class AddMemorySearch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE VIRTUAL TABLE "ConversationMessageSearch" USING fts5(
                    "MessageId" UNINDEXED,
                    "ConversationId" UNINDEXED,
                    "UserId" UNINDEXED,
                    "Content",
                    tokenize = 'unicode61 remove_diacritics 0'
                );
                """);

            migrationBuilder.Sql("""
                CREATE VIRTUAL TABLE "ConversationSummarySearch" USING fts5(
                    "ConversationId" UNINDEXED,
                    "UserId" UNINDEXED,
                    "Title",
                    "Summary",
                    tokenize = 'unicode61 remove_diacritics 0'
                );
                """);

            migrationBuilder.Sql("""
                CREATE VIRTUAL TABLE "MemoryItemSearch" USING fts5(
                    "MemoryItemId" UNINDEXED,
                    "UserId" UNINDEXED,
                    "Text",
                    tokenize = 'unicode61 remove_diacritics 0'
                );
                """);

            migrationBuilder.Sql("""
                CREATE TRIGGER "ConversationMessages_SearchInsert" AFTER INSERT ON "ConversationMessages" BEGIN
                    INSERT INTO "ConversationMessageSearch" ("MessageId", "ConversationId", "UserId", "Content")
                    VALUES (new."Id", new."ConversationId", new."UserId", new."Content");
                END;
                """);

            migrationBuilder.Sql("""
                CREATE TRIGGER "ConversationMessages_SearchUpdate" AFTER UPDATE OF "Content" ON "ConversationMessages" BEGIN
                    UPDATE "ConversationMessageSearch" SET "Content" = new."Content" WHERE "MessageId" = new."Id";
                END;
                """);

            migrationBuilder.Sql("""
                CREATE TRIGGER "Conversations_SearchInsert" AFTER INSERT ON "Conversations" BEGIN
                    INSERT INTO "ConversationSummarySearch" ("ConversationId", "UserId", "Title", "Summary")
                    VALUES (new."Id", new."UserId", new."Title", coalesce(new."Summary", ''));
                END;
                """);

            migrationBuilder.Sql("""
                CREATE TRIGGER "Conversations_SearchUpdate" AFTER UPDATE OF "Title", "Summary" ON "Conversations" BEGIN
                    UPDATE "ConversationSummarySearch" SET "Title" = new."Title", "Summary" = coalesce(new."Summary", '')
                    WHERE "ConversationId" = new."Id";
                END;
                """);

            migrationBuilder.Sql("""
                CREATE TRIGGER "MemoryItems_SearchInsert" AFTER INSERT ON "MemoryItems" BEGIN
                    INSERT INTO "MemoryItemSearch" ("MemoryItemId", "UserId", "Text") VALUES (new."Id", new."UserId", new."Text");
                END;
                """);

            migrationBuilder.Sql("""
                CREATE TRIGGER "MemoryItems_SearchUpdate" AFTER UPDATE OF "Text" ON "MemoryItems" BEGIN
                    UPDATE "MemoryItemSearch" SET "Text" = new."Text" WHERE "MemoryItemId" = new."Id";
                END;
                """);

            // Det, der allerede findes.
            migrationBuilder.Sql("""
                INSERT INTO "ConversationMessageSearch" ("MessageId", "ConversationId", "UserId", "Content")
                SELECT "Id", "ConversationId", "UserId", "Content" FROM "ConversationMessages";
                """);
            migrationBuilder.Sql("""
                INSERT INTO "ConversationSummarySearch" ("ConversationId", "UserId", "Title", "Summary")
                SELECT "Id", "UserId", "Title", coalesce("Summary", '') FROM "Conversations";
                """);
            migrationBuilder.Sql("""
                INSERT INTO "MemoryItemSearch" ("MemoryItemId", "UserId", "Text") SELECT "Id", "UserId", "Text" FROM "MemoryItems";
                """);
            migrationBuilder.Sql("""UPDATE "Conversations" SET "ProcessedAt" = "LastMessageAt" WHERE "LastMessageAt" IS NOT NULL;""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""DROP TRIGGER IF EXISTS "MemoryItems_SearchUpdate";""");
            migrationBuilder.Sql("""DROP TRIGGER IF EXISTS "MemoryItems_SearchInsert";""");
            migrationBuilder.Sql("""DROP TRIGGER IF EXISTS "Conversations_SearchUpdate";""");
            migrationBuilder.Sql("""DROP TRIGGER IF EXISTS "Conversations_SearchInsert";""");
            migrationBuilder.Sql("""DROP TRIGGER IF EXISTS "ConversationMessages_SearchUpdate";""");
            migrationBuilder.Sql("""DROP TRIGGER IF EXISTS "ConversationMessages_SearchInsert";""");
            migrationBuilder.Sql("""DROP TABLE IF EXISTS "MemoryItemSearch";""");
            migrationBuilder.Sql("""DROP TABLE IF EXISTS "ConversationSummarySearch";""");
            migrationBuilder.Sql("""DROP TABLE IF EXISTS "ConversationMessageSearch";""");
        }
    }
}
