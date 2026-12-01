namespace api.Managers.Conversations.Dtos;

public enum SendMessageRejection
{
    Empty,
    TooLong,
    ConversationNotFound,
    NoModel,
    ServerInactive,

    /// <summary>En vedhæftet fil findes ikke (længere) i brugerens dokumenter.</summary>
    AttachmentNotFound,

    /// <summary>Flere vedhæftede filer end ConversationManager.MaxAttachments.</summary>
    TooManyAttachments,

    /// <summary>Projektet, en ny samtale skulle startes i, findes ikke (step 18).</summary>
    ProjectNotFound
}
