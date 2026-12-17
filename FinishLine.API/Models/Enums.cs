namespace FinishLine.API.Models;

/// <summary>The two roles a FinishLine user can register as.</summary>
public enum UserRole
{
    Organiser,
    Participant
}

/// <summary>The type of race an event is.</summary>
public enum EventType
{
    Run,
    Walk,
    Cycle
}

/// <summary>Status of a participant's enrolment in a category.</summary>
public enum EnrolmentStatus
{
    Registered,
    Cancelled
}

/// <summary>Outcome of a participant's race.</summary>
public enum ResultStatus
{
    Finished,
    DNF,
    DSQ
}
