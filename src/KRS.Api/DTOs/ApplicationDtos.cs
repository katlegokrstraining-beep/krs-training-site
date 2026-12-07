using System.ComponentModel.DataAnnotations;
using KRS.Api.Models.Enums;

namespace KRS.Api.DTOs;

public class ApplicationCreateDto
{
    [Range(1, int.MaxValue)]
    public int? LearnerId { get; set; }

    [Range(1, int.MaxValue)]
    public int CourseId { get; set; }

    [StringLength(2000)]
    public string? ApplicantMessage { get; set; }
}

public class ApplicationStatusUpdateDto
{
    public ApplicationStatus Status { get; set; }

    [StringLength(2000)]
    public string? InternalNotes { get; set; }
}

public class ApplicationResponseDto
{
    public int Id { get; set; }
    public string ApplicationNumber { get; set; } = string.Empty;
    public int LearnerId { get; set; }
    public string? LearnerName { get; set; }
    public int CourseId { get; set; }
    public string? CourseTitle { get; set; }
    public ApplicationStatus Status { get; set; }
    public string? ApplicantMessage { get; set; }
    public string? InternalNotes { get; set; }
    public DateTime DateSubmittedUtc { get; set; }
    public DateTime? DateReviewedUtc { get; set; }
    public int DocumentCount { get; set; }
}

public class ApplicationDocumentResponseDto
{
    public int Id { get; set; }
    public int LearnerApplicationId { get; set; }
    public string DocumentType { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public DateTime UploadedUtc { get; set; }
}
