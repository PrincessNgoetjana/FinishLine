using System.ComponentModel.DataAnnotations;

namespace FinishLine.API.Models;

/// <summary>Links a participant to a category (and through it, to the event).</summary>
public class Enrolment
{
    [Key]
    public int EnrolmentID { get; set; }

    public int ParticipantID { get; set; }

    public int CategoryID { get; set; }

    public DateTime EnrolmentDate { get; set; } = DateTime.UtcNow;

    public EnrolmentStatus Status { get; set; } = EnrolmentStatus.Registered;

    public Participant? Participant { get; set; }
    public Category? Category { get; set; }
    public Result? Result { get; set; }
}
