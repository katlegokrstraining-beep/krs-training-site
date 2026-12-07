using System.ComponentModel.DataAnnotations;
using KRS.Api.Models.Enums;

namespace KRS.Api.Models;

/// <summary>
/// A person registered or being considered for training with KRS.
/// This entity is owned by the KRS application and is not linked to Thuto Ke Matla.
/// </summary>
public class Learner
{
    public int Id { get; set; }

    [Required]
    [StringLength(30)]
    public string LearnerNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string FirstNames { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string Surname { get; set; } = string.Empty;

    [StringLength(30)]
    public string? IdentificationOrPassportNumber { get; set; }

    [DataType(DataType.Date)]
    public DateTime? DateOfBirth { get; set; }

    [StringLength(30)]
    public string? Gender { get; set; }

    [StringLength(50)]
    public string? Citizenship { get; set; }

    [EmailAddress]
    [StringLength(256)]
    public string? EmailAddress { get; set; }

    [Phone]
    [StringLength(30)]
    public string? MobileNumber { get; set; }

    [Phone]
    [StringLength(30)]
    public string? AlternativeMobileNumber { get; set; }

    [StringLength(500)]
    public string? PhysicalAddress { get; set; }

    [StringLength(80)]
    public string? Province { get; set; }

    [StringLength(15)]
    public string? PostalCode { get; set; }

    [StringLength(150)]
    public string? HighestQualification { get; set; }

    [StringLength(150)]
    public string? FieldOfStudy { get; set; }

    public LearnerStatus Status { get; set; } = LearnerStatus.Applicant;

    public bool PopiaConsent { get; set; }

    public DateTime? PopiaConsentDateUtc { get; set; }

    public DateTime DateCreatedUtc { get; set; } = DateTime.UtcNow;

    public DateTime? DateUpdatedUtc { get; set; }
}
