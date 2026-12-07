using System.ComponentModel.DataAnnotations;

namespace KRS.Api.Models;

/// <summary>
/// A grouping used to organise KRS training courses.
/// </summary>
public class CourseCategory
{
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<Course> Courses { get; set; } = new List<Course>();
}
