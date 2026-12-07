using api.Data.Configurations;
using api.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace api.Data;

public class ApiDbContext(DbContextOptions<ApiDbContext> options) : DbContext(options)
{
    public DbSet<ApiKey> ApiKeys => Set<ApiKey>();
    public DbSet<AiServer> AiServers => Set<AiServer>();
    public DbSet<AiServerModel> AiServerModels => Set<AiServerModel>();
    public DbSet<ModelOperation> ModelOperations => Set<ModelOperation>();
    public DbSet<AiServerGpu> AiServerGpus => Set<AiServerGpu>();
    public DbSet<ModelRole> ModelRoles => Set<ModelRole>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<ConversationMessage> ConversationMessages => Set<ConversationMessage>();
    public DbSet<ToolPermission> ToolPermissions => Set<ToolPermission>();
    public DbSet<UserSetting> UserSettings => Set<UserSetting>();
    public DbSet<Avatar> Avatars => Set<Avatar>();
    public DbSet<DocumentFolder> DocumentFolders => Set<DocumentFolder>();
    public DbSet<DocumentFile> DocumentFiles => Set<DocumentFile>();
    public DbSet<DocumentFileVersion> DocumentFileVersions => Set<DocumentFileVersion>();
    public DbSet<DocumentFileConversion> DocumentFileConversions => Set<DocumentFileConversion>();
    public DbSet<DocumentChunk> DocumentChunks => Set<DocumentChunk>();
    public DbSet<WebSearchProvider> WebSearchProviders => Set<WebSearchProvider>();
    public DbSet<McpServer> McpServers => Set<McpServer>();
    public DbSet<McpServerTool> McpServerTools => Set<McpServerTool>();
    public DbSet<MemoryItem> MemoryItems => Set<MemoryItem>();
    public DbSet<Meeting> Meetings => Set<Meeting>();
    public DbSet<MeetingParticipant> MeetingParticipants => Set<MeetingParticipant>();
    public DbSet<MeetingNote> MeetingNotes => Set<MeetingNote>();
    public DbSet<MeetingMarker> MeetingMarkers => Set<MeetingMarker>();
    public DbSet<TranscriptSegment> TranscriptSegments => Set<TranscriptSegment>();
    public DbSet<MeetingReport> MeetingReports => Set<MeetingReport>();
    public DbSet<MeetingReportItem> MeetingReportItems => Set<MeetingReportItem>();
    public DbSet<TaskItem> TaskItems => Set<TaskItem>();
    public DbSet<Deliverable> Deliverables => Set<Deliverable>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectNote> ProjectNotes => Set<ProjectNote>();
    public DbSet<ConversationProject> ConversationProjects => Set<ConversationProject>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<PushDevice> PushDevices => Set<PushDevice>();
    public DbSet<Reminder> Reminders => Set<Reminder>();
    public DbSet<CalendarEvent> CalendarEvents => Set<CalendarEvent>();
    public DbSet<KnownUser> KnownUsers => Set<KnownUser>();
    public DbSet<NotificationSetting> NotificationSettings => Set<NotificationSetting>();
    public DbSet<Mailbox> Mailboxes => Set<Mailbox>();
    public DbSet<MailboxFolder> MailboxFolders => Set<MailboxFolder>();
    public DbSet<MailMessage> MailMessages => Set<MailMessage>();
    public DbSet<MailAttachment> MailAttachments => Set<MailAttachment>();
    public DbSet<DocumentChunkEmbedding> DocumentChunkEmbeddings => Set<DocumentChunkEmbedding>();
    public DbSet<MemoryItemEmbedding> MemoryItemEmbeddings => Set<MemoryItemEmbedding>();
    public DbSet<ConversationEmbedding> ConversationEmbeddings => Set<ConversationEmbedding>();
    public DbSet<MailMessageEmbedding> MailMessageEmbeddings => Set<MailMessageEmbedding>();
    public DbSet<WorkFile> WorkFiles => Set<WorkFile>();
    public DbSet<SpeechAbbreviation> SpeechAbbreviations => Set<SpeechAbbreviation>();
    public DbSet<ReadAloudProfile> ReadAloudProfiles => Set<ReadAloudProfile>();
    public DbSet<Person> People => Set<Person>();
    public DbSet<PersonFact> PersonFacts => Set<PersonFact>();
    public DbSet<PersonRelation> PersonRelations => Set<PersonRelation>();
    public DbSet<PersonFactEmbedding> PersonFactEmbeddings => Set<PersonFactEmbedding>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApiDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Tidspunkter læses som UTC (data/Configurations/UtcDateTimeConverter.cs).
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<EntityBase>())
        {
            if (entry.State == EntityState.Added) entry.Entity.CreatedAt = now;
            if (entry.State is EntityState.Added or EntityState.Modified) entry.Entity.UpdatedAt = now;
        }
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }
}
