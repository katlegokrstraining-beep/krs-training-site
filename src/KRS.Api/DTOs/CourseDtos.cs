using System.ComponentModel.DataAnnotations;
using KRS.Api.Models.Enums;

namespace KRS.Api.DTOs;

public class CourseCategoryCreateDto
{
    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;
}

public class CourseCategoryResponseDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public int CourseCount { get; set; }
}

public class CourseCreateDto
{
    [Required, StringLength(30)]
    public string CourseCode { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [StringLength(50)]
    public string? SaqaId { get; set; }

    [Range(0, 20)]
    public int? NqfLevel { get; set; }

    [Range(typeof(decimal), "0", "100000000")]
    public decimal Price { get; set; }

    public ProgrammeType ProgrammeType { get; set; } = ProgrammeType.Other;

    [Range(1, int.MaxValue)]
    public int CourseCategoryId { get; set; }

    public bool IsActive { get; set; } = true;
}

public class CourseResponseDto
{
    public int Id { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? SaqaId { get; set; }
    public int? NqfLevel { get; set; }
    public decimal Price { get; set; }
    public ProgrammeType ProgrammeType { get; set; }
    public int CourseCategoryId { get; set; }
    public string? CategoryName { get; set; }
    public bool IsActive { get; set; }
    public DateTime DateCreatedUtc { get; set; }
    public int ModuleCount { get; set; }
}
