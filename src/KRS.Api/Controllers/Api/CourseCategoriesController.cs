using KRS.Api.Data;
using KRS.Api.DTOs;
using KRS.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KRS.Api.Controllers.Api;

[ApiController]
[Authorize]
[Route("api/course-categories")]
public class CourseCategoriesController : ControllerBase
{
    private readonly KrsDbContext _context;

    public CourseCategoriesController(KrsDbContext context) => _context = context;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CourseCategoryResponseDto>>> GetAll(
        [FromQuery] bool activeOnly = false,
        CancellationToken cancellationToken = default)
    {
        var query = _context.CourseCategories.AsNoTracking();
        if (activeOnly) query = query.Where(x => x.IsActive);

        var categories = await query.OrderBy(x => x.Name)
            .Select(x => new CourseCategoryResponseDto
            {
                Id = x.Id,
                Name = x.Name,
                Description = x.Description,
                IsActive = x.IsActive,
                CourseCount = x.Courses.Count
            })
            .ToListAsync(cancellationToken);

        return Ok(categories);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CourseCategoryResponseDto>> GetById(
        int id, CancellationToken cancellationToken)
    {
        var category = await _context.CourseCategories.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new CourseCategoryResponseDto
            {
                Id = x.Id,
                Name = x.Name,
                Description = x.Description,
                IsActive = x.IsActive,
                CourseCount = x.Courses.Count
            })
            .FirstOrDefaultAsync(cancellationToken);

        return category is null ? NotFound() : Ok(category);
    }

    [HttpPost]
    [Authorize(Policy = "ManageCourses")]
    public async Task<ActionResult<CourseCategoryResponseDto>> Create(
        CourseCategoryCreateDto request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        if (await _context.CourseCategories.AnyAsync(
            x => x.Name == name, cancellationToken))
            return Conflict(new { message = "A course category with this name already exists." });

        var category = new CourseCategory
        {
            Name = name,
            Description = CleanOptional(request.Description),
            IsActive = request.IsActive
        };

        _context.CourseCategories.Add(category);
        await _context.SaveChangesAsync(cancellationToken);

        var response = new CourseCategoryResponseDto
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description,
            IsActive = category.IsActive,
            CourseCount = 0
        };

        return CreatedAtAction(nameof(GetById), new { id = category.Id }, response);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "ManageCourses")]
    public async Task<ActionResult<CourseCategoryResponseDto>> Update(
        int id, CourseCategoryCreateDto request, CancellationToken cancellationToken)
    {
        var category = await _context.CourseCategories
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (category is null) return NotFound();

        var name = request.Name.Trim();
        if (await _context.CourseCategories.AnyAsync(
            x => x.Id != id && x.Name == name, cancellationToken))
            return Conflict(new { message = "A course category with this name already exists." });

        category.Name = name;
        category.Description = CleanOptional(request.Description);
        category.IsActive = request.IsActive;
        await _context.SaveChangesAsync(cancellationToken);

        var courseCount = await _context.Courses.CountAsync(
            x => x.CourseCategoryId == id, cancellationToken);

        return Ok(new CourseCategoryResponseDto
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description,
            IsActive = category.IsActive,
            CourseCount = courseCount
        });
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "ManageCourses")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var category = await _context.CourseCategories
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (category is null) return NotFound();

        if (await _context.Courses.AnyAsync(
            x => x.CourseCategoryId == id, cancellationToken))
            return Conflict(new { message = "This category cannot be deleted while courses are assigned to it. Deactivate it instead." });

        _context.CourseCategories.Remove(category);
        await _context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static string? CleanOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
