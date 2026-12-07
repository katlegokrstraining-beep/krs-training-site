using System.ComponentModel.DataAnnotations;

namespace KRS.Api.Models;

/// <summary>
/// A learning module that forms part of a KRS course.
/// </summary>
public class CourseModule
{
    public int Id { get; set; }

    [Required]
    [StringLength(30)]
    public string ModuleCode { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string ModuleName { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [Range(0, 10000)]
    public int? Credits { get; set; }

    [Required]
    public int CourseId { get; set; }

    public Course? Course { get; set; }
}
