using FinishLine.API.Models;

namespace FinishLine.API.Dtos;

/// <summary>An enrolment: the link between a participant, an event and the chosen category.</summary>
public class EnrolmentResponse
{
    public int EnrolmentId { get; set; }

    public int ParticipantId { get; set; }
    public string ParticipantName { get; set; } = string.Empty;
    public string ParticipantEmail { get; set; } = string.Empty;

    public int EventId { get; set; }
    public string EventName { get; set; } = string.Empty;
    public DateOnly EventDate { get; set; }

    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;

    public DateTime EnrolmentDate { get; set; }
    public EnrolmentStatus Status { get; set; }
}
