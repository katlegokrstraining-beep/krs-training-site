using System.ComponentModel.DataAnnotations;
using KRS.Api.Models.Enums;

namespace KRS.Api.Models;

/// <summary>
/// An application by a learner to attend a specific KRS course.
/// </summary>
public class LearnerApplication
{
    public int Id { get; set; }

    [Required, StringLength(30)]
    public string ApplicationNumber { get; set; } = string.Empty;

    [Required]
    public int LearnerId { get; set; }
    public Learner? Learner { get; set; }

    [Required]
    public int CourseId { get; set; }
    public Course? Course { get; set; }

    public ApplicationStatus Status { get; set; } = ApplicationStatus.Submitted;

    [StringLength(2000)]
    public string? ApplicantMessage { get; set; }

    [StringLength(2000)]
    public string? InternalNotes { get; set; }

    public DateTime DateSubmittedUtc { get; set; } = DateTime.UtcNow;
    public DateTime? DateReviewedUtc { get; set; }
    public string? ReviewedByUserId { get; set; }

    public ICollection<ApplicationDocument> Documents { get; set; } = new List<ApplicationDocument>();
}
