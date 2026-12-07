using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using KRS.Api.Models.Enums;

namespace KRS.Api.Models;

/// <summary>
/// A training course or programme delivered by KRS.
/// </summary>
public class Course
{
    public int Id { get; set; }

    [Required]
    [StringLength(30)]
    public string CourseCode { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [StringLength(50)]
    public string? SaqaId { get; set; }

    [Range(0, 20)]
    public int? NqfLevel { get; set; }

    [Range(0, 100000000)]
    [Column(TypeName = "decimal(18,2)")]
    public decimal Price { get; set; }

    public ProgrammeType ProgrammeType { get; set; } = ProgrammeType.Other;

    [Required]
    public int CourseCategoryId { get; set; }

    public CourseCategory? Category { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime DateCreatedUtc { get; set; } = DateTime.UtcNow;

    public ICollection<CourseModule> Modules { get; set; } = new List<CourseModule>();
}
