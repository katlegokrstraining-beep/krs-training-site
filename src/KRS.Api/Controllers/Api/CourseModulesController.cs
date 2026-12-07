using KRS.Api.Data;
using KRS.Api.DTOs;
using KRS.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KRS.Api.Controllers.Api;

[ApiController]
[Authorize]
[Route("api/courses/{courseId:int}/modules")]
public class CourseModulesController : ControllerBase
{
    private readonly KrsDbContext _context;

    public CourseModulesController(KrsDbContext context) => _context = context;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CourseModuleResponseDto>>> GetAll(
        int courseId, CancellationToken cancellationToken)
    {
        if (!await _context.Courses.AnyAsync(x => x.Id == courseId, cancellationToken))
            return NotFound(new { message = "The course was not found." });

        var modules = await _context.CourseModules.AsNoTracking()
            .Where(x => x.CourseId == courseId)
            .OrderBy(x => x.ModuleName)
            .ToListAsync(cancellationToken);

        return Ok(modules.Select(ToResponse));
    }

    [HttpGet("{moduleId:int}")]
    public async Task<ActionResult<CourseModuleResponseDto>> GetById(
        int courseId, int moduleId, CancellationToken cancellationToken)
    {
        var module = await _context.CourseModules.AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.CourseId == courseId && x.Id == moduleId, cancellationToken);

        return module is null ? NotFound() : Ok(ToResponse(module));
    }

    [HttpPost]
    [Authorize(Policy = "ManageCourses")]
    public async Task<ActionResult<CourseModuleResponseDto>> Create(
        int courseId, CourseModuleCreateDto request, CancellationToken cancellationToken)
    {
        if (!await _context.Courses.AnyAsync(x => x.Id == courseId, cancellationToken))
            return NotFound(new { message = "The course was not found." });

        var code = request.ModuleCode.Trim();
        if (await _context.CourseModules.AnyAsync(
            x => x.CourseId == courseId && x.ModuleCode == code, cancellationToken))
            return Conflict(new { message = "This module code already exists for the selected course." });

        var module = new CourseModule
        {
            CourseId = courseId,
            ModuleCode = code,
            ModuleName = request.ModuleName.Trim(),
            Description = CleanOptional(request.Description),
            Credits = request.Credits
        };

        _context.CourseModules.Add(module);
        await _context.SaveChangesAsync(cancellationToken);

        var response = ToResponse(module);
        return CreatedAtAction(nameof(GetById),
            new { courseId, moduleId = module.Id }, response);
    }

    [HttpPut("{moduleId:int}")]
    [Authorize(Policy = "ManageCourses")]
    public async Task<ActionResult<CourseModuleResponseDto>> Update(
        int courseId, int moduleId, CourseModuleCreateDto request,
        CancellationToken cancellationToken)
    {
        var module = await _context.CourseModules.FirstOrDefaultAsync(
            x => x.CourseId == courseId && x.Id == moduleId, cancellationToken);
        if (module is null) return NotFound();

        var code = request.ModuleCode.Trim();
        if (await _context.CourseModules.AnyAsync(
            x => x.CourseId == courseId && x.Id != moduleId && x.ModuleCode == code,
            cancellationToken))
            return Conflict(new { message = "This module code already exists for the selected course." });

        module.ModuleCode = code;
        module.ModuleName = request.ModuleName.Trim();
        module.Description = CleanOptional(request.Description);
        module.Credits = request.Credits;

        await _context.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(module));
    }

    [HttpDelete("{moduleId:int}")]
    [Authorize(Policy = "ManageCourses")]
    public async Task<IActionResult> Delete(
        int courseId, int moduleId, CancellationToken cancellationToken)
    {
        var module = await _context.CourseModules.FirstOrDefaultAsync(
            x => x.CourseId == courseId && x.Id == moduleId, cancellationToken);
        if (module is null) return NotFound();

        _context.CourseModules.Remove(module);
        await _context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static string? CleanOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static CourseModuleResponseDto ToResponse(CourseModule x) => new()
    {
        Id = x.Id,
        ModuleCode = x.ModuleCode,
        ModuleName = x.ModuleName,
        Description = x.Description,
        Credits = x.Credits,
        CourseId = x.CourseId
    };
}
