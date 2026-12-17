namespace FinishLine.Web.Models.Api;

// Mirrors of the API's enums. They travel as text (e.g. "Organiser") in the JSON.

public enum UserRole { Organiser, Participant }

public enum EventType { Run, Walk, Cycle }

public enum EnrolmentStatus { Registered, Cancelled }

public enum ResultStatus { Finished, DNF, DSQ }
