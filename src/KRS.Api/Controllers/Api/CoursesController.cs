using KRS.Api.Data;
using KRS.Api.DTOs;
using KRS.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KRS.Api.Controllers.Api;

[ApiController]
[Authorize]
[Route("api/courses")]
public class CoursesController : ControllerBase
{
    private readonly KrsDbContext _context;

    public CoursesController(KrsDbContext context) => _context = context;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CourseResponseDto>>> GetAll(
        [FromQuery] string? search,
        [FromQuery] int? categoryId,
        [FromQuery] string? programmeType,
        [FromQuery] bool activeOnly = false,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Courses.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x =>
                x.Title.Contains(term) ||
                x.CourseCode.Contains(term) ||
                (x.SaqaId != null && x.SaqaId.Contains(term)));
        }

        if (categoryId.HasValue)
            query = query.Where(x => x.CourseCategoryId == categoryId.Value);

        if (activeOnly)
            query = query.Where(x => x.IsActive);

        if (!string.IsNullOrWhiteSpace(programmeType))
        {
            if (!Enum.TryParse<KRS.Api.Models.Enums.ProgrammeType>(
                programmeType, true, out var parsed) ||
                !Enum.IsDefined(parsed))
                return BadRequest(new { message = "The programmeType filter is invalid." });

            query = query.Where(x => x.ProgrammeType == parsed);
        }

        var courses = await query.OrderBy(x => x.Title)
            .Select(x => ToResponse(x))
            .ToListAsync(cancellationToken);

        return Ok(courses);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CourseResponseDto>> GetById(
        int id, CancellationToken cancellationToken)
    {
        var course = await _context.Courses.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => ToResponse(x))
            .FirstOrDefaultAsync(cancellationToken);

        return course is null ? NotFound() : Ok(course);
    }

    [HttpPost]
    public async Task<ActionResult<CourseResponseDto>> Create(
        CourseCreateDto request, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(request.ProgrammeType))
            return BadRequest(new { message = "The programme type is invalid." });

        if (!await _context.CourseCategories.AnyAsync(
            x => x.Id == request.CourseCategoryId, cancellationToken))
            return BadRequest(new { message = "The selected course category does not exist." });

        var code = request.CourseCode.Trim();
        if (await _context.Courses.AnyAsync(x => x.CourseCode == code, cancellationToken))
            return Conflict(new { message = "A course with this course code already exists." });

        var course = new Course
        {
            CourseCode = code,
            Title = request.Title.Trim(),
            Description = CleanOptional(request.Description),
            SaqaId = CleanOptional(request.SaqaId),
            NqfLevel = request.NqfLevel,
            Price = request.Price,
            ProgrammeType = request.ProgrammeType,
            CourseCategoryId = request.CourseCategoryId,
            IsActive = request.IsActive
        };

        _context.Courses.Add(course);
        await _context.SaveChangesAsync(cancellationToken);

        var response = await _context.Courses.AsNoTracking()
            .Where(x => x.Id == course.Id)
            .Select(x => ToResponse(x))
            .FirstAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = course.Id }, response);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CourseResponseDto>> Update(
        int id, CourseCreateDto request, CancellationToken cancellationToken)
    {
        var course = await _context.Courses
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (course is null) return NotFound();

        if (!Enum.IsDefined(request.ProgrammeType))
            return BadRequest(new { message = "The programme type is invalid." });

        if (!await _context.CourseCategories.AnyAsync(
            x => x.Id == request.CourseCategoryId, cancellationToken))
            return BadRequest(new { message = "The selected course category does not exist." });

        var code = request.CourseCode.Trim();
        if (await _context.Courses.AnyAsync(
            x => x.Id != id && x.CourseCode == code, cancellationToken))
            return Conflict(new { message = "A course with this course code already exists." });

        course.CourseCode = code;
        course.Title = request.Title.Trim();
        course.Description = CleanOptional(request.Description);
        course.SaqaId = CleanOptional(request.SaqaId);
        course.NqfLevel = request.NqfLevel;
        course.Price = request.Price;
        course.ProgrammeType = request.ProgrammeType;
        course.CourseCategoryId = request.CourseCategoryId;
        course.IsActive = request.IsActive;

        await _context.SaveChangesAsync(cancellationToken);

        var response = await _context.Courses.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => ToResponse(x))
            .FirstAsync(cancellationToken);

        return Ok(response);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var course = await _context.Courses
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (course is null) return NotFound();

        _context.Courses.Remove(course);
        await _context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static string? CleanOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static CourseResponseDto ToResponse(Course x) => new()
    {
        Id = x.Id,
        CourseCode = x.CourseCode,
        Title = x.Title,
        Description = x.Description,
        SaqaId = x.SaqaId,
        NqfLevel = x.NqfLevel,
        Price = x.Price,
        ProgrammeType = x.ProgrammeType,
        CourseCategoryId = x.CourseCategoryId,
        CategoryName = x.Category == null ? null : x.Category.Name,
        IsActive = x.IsActive,
        DateCreatedUtc = x.DateCreatedUtc,
        ModuleCount = x.Modules.Count
    };
}
