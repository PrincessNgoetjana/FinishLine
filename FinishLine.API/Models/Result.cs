using System.ComponentModel.DataAnnotations;

namespace FinishLine.API.Models;

/// <summary>A participant's finish time and position for one enrolment.</summary>
public class Result
{
    [Key]
    public int ResultID { get; set; }

    public int EnrolmentID { get; set; }

    public TimeSpan? FinishTime { get; set; }

    public int? Position { get; set; }

    public ResultStatus Status { get; set; } = ResultStatus.Finished;

    public Enrolment? Enrolment { get; set; }
}
