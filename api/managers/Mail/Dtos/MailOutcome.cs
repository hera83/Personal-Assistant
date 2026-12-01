namespace api.Managers.Mail.Dtos;

/// <summary>Udfaldet af en handling med postkassen eller en mail (managers.md regel 5). Controlleren oversætter til statuskoder.</summary>
public enum MailOutcome
{
    Success,

    /// <summary>Mailen, vedhæftningen eller dokumentet findes ikke (eller tilhører en anden bruger).</summary>
    NotFound,

    /// <summary>Brugeren har ingen postkasse at læse eller sende fra (er ikke ejer, og der er ingen Systemets afsender).</summary>
    NoMailbox,

    /// <summary>Et felt er ugyldigt. Field er feltets navn.</summary>
    Invalid,

    /// <summary>Handlingen kan ikke lade sig gøre lige nu, fx en vedhæftning, der ikke kan gemmes i Dokumenter.</summary>
    Conflict
}
