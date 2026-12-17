using System.ComponentModel.DataAnnotations;
using FinishLine.API.Models;

namespace FinishLine.API.Dtos;

/// <summary>Data needed to capture a result for an enrolment.</summary>
public class CreateResultRequest
{
    /// <summary>The participant's enrolment in this category.</summary>
    /// <example>1</example>
    [Required]
    public int? EnrolmentId { get; set; }

    /// <summary>Finish time (hh:mm:ss). Required when Status is Finished.</summary>
    /// <example>00:45:30</example>
    public TimeSpan? FinishTime { get; set; }

    /// <summary>Finishing position. Required when Status is Finished.</summary>
    /// <example>3</example>
    [Range(1, int.MaxValue)]
    public int? Position { get; set; }

    /// <summary>Finished, DNF (did not finish) or DSQ (disqualified).</summary>
    /// <example>Finished</example>
    [Required]
    public ResultStatus? Status { get; set; }
}

/// <summary>Data needed to correct a captured result.</summary>
public class UpdateResultRequest
{
    /// <example>00:44:58</example>
    public TimeSpan? FinishTime { get; set; }

    /// <example>2</example>
    [Range(1, int.MaxValue)]
    public int? Position { get; set; }

    /// <example>Finished</example>
    [Required]
    public ResultStatus? Status { get; set; }
}

/// <summary>A result as returned by the API.</summary>
public class ResultResponse
{
    public int ResultId { get; set; }
    public int EnrolmentId { get; set; }
    public int ParticipantId { get; set; }
    public string ParticipantName { get; set; } = string.Empty;
    public int EventId { get; set; }
    public string EventName { get; set; } = string.Empty;
    public DateOnly EventDate { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public TimeSpan? FinishTime { get; set; }
    public int? Position { get; set; }
    public ResultStatus Status { get; set; }

    /// <summary>Number of Finished results in this category, e.g. Position 47 of TotalFinishers 312.</summary>
    public int TotalFinishers { get; set; }
}
