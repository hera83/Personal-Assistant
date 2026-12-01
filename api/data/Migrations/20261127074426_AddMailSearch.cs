using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace api.data.Migrations
{
    /// <summary>
    /// Søgeindekset til mails (step 20): FTS5-tabellen MailMessageSearch med emne, afsender og tekst. Bevidst afvigelse fra dbcontext.md
    /// regel 9 (api/.claude/CLAUDE.md): EF Core kan ikke modellere FTS5-tabeller, så migrationen er genereret tom og udfyldt i hånden som
    /// AddMemorySearch. Id'erne er UNINDEXED, fordi tabellen har en Guid som nøgle. Triggere holder indekset ved lige, når der indsættes og
    /// rettes. Der er ingen trigger ved sletning (samme grund som i AddMemorySearch): MailMessageRepository sletter selv i indekset med én
    /// sætning pr. sletning. Indekset fyldes med de mails, der findes, så Up efter Down også kan finde dem.
    /// </summary>
    public partial class AddMailSearch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE VIRTUAL TABLE "MailMessageSearch" USING fts5(
                    "MailMessageId" UNINDEXED,
                    "UserId" UNINDEXED,
                    "Subject",
                    "Sender",
                    "Body",
                    tokenize = 'unicode61 remove_diacritics 0'
                );
                """);
            migrationBuilder.Sql("""
                CREATE TRIGGER "MailMessages_SearchInsert" AFTER INSERT ON "MailMessages" BEGIN
                    INSERT INTO "MailMessageSearch" ("MailMessageId", "UserId", "Subject", "Sender", "Body")
                    VALUES (new."Id", new."UserId", new."Subject", new."FromName" || ' ' || new."FromAddress", new."TextBody");
                END;
                """);
            migrationBuilder.Sql("""
                CREATE TRIGGER "MailMessages_SearchUpdate" AFTER UPDATE OF "Subject", "FromName", "FromAddress", "TextBody" ON "MailMessages" BEGIN
                    UPDATE "MailMessageSearch"
                    SET "Subject" = new."Subject", "Sender" = new."FromName" || ' ' || new."FromAddress", "Body" = new."TextBody"
                    WHERE "MailMessageId" = new."Id";
                END;
                """);
            migrationBuilder.Sql("""
                INSERT INTO "MailMessageSearch" ("MailMessageId", "UserId", "Subject", "Sender", "Body")
                SELECT "Id", "UserId", "Subject", "FromName" || ' ' || "FromAddress", "TextBody" FROM "MailMessages";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""DROP TRIGGER IF EXISTS "MailMessages_SearchUpdate";""");
            migrationBuilder.Sql("""DROP TRIGGER IF EXISTS "MailMessages_SearchInsert";""");
            migrationBuilder.Sql("""DROP TABLE IF EXISTS "MailMessageSearch";""");
        }
    }
}
