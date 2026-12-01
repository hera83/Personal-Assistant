namespace api.Data.Models;

/// <summary>Om et punkt i et referat blev besluttet i mødet, eller om assistenten foreslår det ud fra mødet.</summary>
public enum MeetingItemOrigin
{
    Decided,
    Suggested
}
