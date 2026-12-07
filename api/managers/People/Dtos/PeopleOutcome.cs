namespace api.Managers.People.Dtos;

/// <summary>Udfaldet af en ændring i personregistret.</summary>
public enum PeopleOutcome
{
    Success,

    /// <summary>Personen, oplysningen eller en af personerne i relationen findes ikke hos brugeren.</summary>
    NotFound,

    /// <summary>Et felt er forkert. Field og Message siger hvilket og hvorfor.</summary>
    Invalid,

    /// <summary>Det findes allerede, en grænse er nået, eller brugeren har ikke markeret sig selv endnu. Message siger hvad.</summary>
    Conflict
}
