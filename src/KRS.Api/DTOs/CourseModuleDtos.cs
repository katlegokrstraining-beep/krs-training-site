using System.ComponentModel.DataAnnotations;

namespace KRS.Api.DTOs;

public class CourseModuleCreateDto
{
    [Required, StringLength(30)]
    public string ModuleCode { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string ModuleName { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [Range(0, 10000)]
    public int? Credits { get; set; }
}

public class CourseModuleResponseDto
{
    public int Id { get; set; }
    public string ModuleCode { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? Credits { get; set; }
    public int CourseId { get; set; }
}
