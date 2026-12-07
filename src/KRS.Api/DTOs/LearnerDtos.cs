using System.ComponentModel.DataAnnotations;
using KRS.Api.Models.Enums;

namespace KRS.Api.DTOs;

public class LearnerCreateDto
{
    [Required, StringLength(30)]
    public string LearnerNumber { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string FirstNames { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Surname { get; set; } = string.Empty;

    [StringLength(30)]
    public string? IdentificationOrPassportNumber { get; set; }

    public DateTime? DateOfBirth { get; set; }

    [StringLength(30)]
    public string? Gender { get; set; }

    [StringLength(50)]
    public string? Citizenship { get; set; }

    [EmailAddress, StringLength(256)]
    public string? EmailAddress { get; set; }

    [Phone, StringLength(30)]
    public string? MobileNumber { get; set; }

    [Phone, StringLength(30)]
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
}

public class LearnerUpdateDto : LearnerCreateDto
{
}

public class LearnerResponseDto
{
    public int Id { get; set; }
    public string LearnerNumber { get; set; } = string.Empty;
    public string FirstNames { get; set; } = string.Empty;
    public string Surname { get; set; } = string.Empty;
    public string? IdentificationOrPassportNumber { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? Citizenship { get; set; }
    public string? EmailAddress { get; set; }
    public string? MobileNumber { get; set; }
    public string? AlternativeMobileNumber { get; set; }
    public string? PhysicalAddress { get; set; }
    public string? Province { get; set; }
    public string? PostalCode { get; set; }
    public string? HighestQualification { get; set; }
    public string? FieldOfStudy { get; set; }
    public LearnerStatus Status { get; set; }
    public bool PopiaConsent { get; set; }
    public DateTime? PopiaConsentDateUtc { get; set; }
    public DateTime DateCreatedUtc { get; set; }
    public DateTime? DateUpdatedUtc { get; set; }
}
