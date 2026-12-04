namespace api.Infrastructure.Realtime;

/// <summary>Det, en oplæsning sender til klienten (step 56). RealtimeMapper gør dem til beskeder i realtidsprotokollen.</summary>
public enum ReadAloudEventKind
{
    /// <summary>read_aloud_start: oplæsningen begynder.</summary>
    Start,

    /// <summary>read_aloud_progress: hvor langt den er nået, og om den holder pause.</summary>
    Progress,

    /// <summary>read_aloud_end: færdig, stoppet eller fejl.</summary>
    End,

    /// <summary>audio_start med readId: lyden til én sætning begynder.</summary>
    AudioStart,

    /// <summary>En binær ramme med PCM16.</summary>
    Audio,

    /// <summary>audio_end med readId: lyden til sætningen er sendt.</summary>
    AudioEnd
}
