namespace api.Data.Models;

/// <summary>Hvem et afsnit i transskriptionen er fra (step 15). Talernavne kommer senere. Gemmes som tekst.</summary>
public enum TranscriptSpeaker
{
    /// <summary>Det, der blev sagt i mødet.</summary>
    Participant,

    /// <summary>Assistentens svar, når nogen sagde dens navn.</summary>
    Assistant
}
