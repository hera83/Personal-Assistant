namespace api.Data.Models;

/// <summary>Hvor ofte en aftale gentages (step 21). Gentagelsen regnes i dansk tid ud fra første gang.</summary>
public enum CalendarRecurrence
{
    None,
    Daily,
    Weekly,
    Monthly,
    Yearly
}
