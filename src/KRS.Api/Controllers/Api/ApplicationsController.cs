using KRS.Api.Authorization;
using KRS.Api.Data;
using KRS.Api.DTOs;
using KRS.Api.Models;
using KRS.Api.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KRS.Api.Controllers.Api;

[ApiController]
[Authorize]
[Route("api/applications")]
public class ApplicationsController : ControllerBase
{
    private readonly KrsDbContext _context;

    public ApplicationsController(KrsDbContext context) => _context = context;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ApplicationResponseDto>>> GetAll(
        [FromQuery] int? learnerId,
        [FromQuery] int? courseId,
        [FromQuery] ApplicationStatus? status,
        CancellationToken cancellationToken)
    {
        int? ownedLearnerId = null;
        if (User.IsInRole(KrsRoles.Learner))
        {
            ownedLearnerId = await LearnerOwnership.FindCurrentLearnerIdAsync(
                User, _context, cancellationToken);
            if (!ownedLearnerId.HasValue) return Forbid();
        }
        else if (!CanReviewApplications())
        {
            return Forbid();
        }

        var query = _context.LearnerApplications
            .AsNoTracking()
            .Include(x => x.Learner)
            .Include(x => x.Course)
            .Include(x => x.Documents)
            .AsQueryable();

        if (ownedLearnerId.HasValue)
            query = query.Where(x => x.LearnerId == ownedLearnerId.Value);
        else if (learnerId.HasValue)
            query = query.Where(x => x.LearnerId == learnerId.Value);
        if (courseId.HasValue)
            query = query.Where(x => x.CourseId == courseId.Value);
        if (status.HasValue)
        {
            if (!Enum.IsDefined(status.Value))
                return BadRequest(new { message = "The application status filter is invalid." });
            query = query.Where(x => x.Status == status.Value);
        }

        var applications = await query
            .OrderByDescending(x => x.DateSubmittedUtc)
            .ToListAsync(cancellationToken);

        return Ok(applications.Select(x => ToResponse(x, !User.IsInRole(KrsRoles.Learner))));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApplicationResponseDto>> GetById(
        int id, CancellationToken cancellationToken)
    {
        if (User.IsInRole(KrsRoles.Learner))
        {
            if (!await LearnerOwnership.OwnsApplicationAsync(
                User, _context, id, cancellationToken))
                return NotFound();
        }
        else if (!CanReviewApplications())
        {
            return Forbid();
        }

        var application = await _context.LearnerApplications
            .AsNoTracking()
            .Include(x => x.Learner)
            .Include(x => x.Course)
            .Include(x => x.Documents)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return application is null ? NotFound() : Ok(ToResponse(application, !User.IsInRole(KrsRoles.Learner)));
    }

    [HttpPost]
    public async Task<ActionResult<ApplicationResponseDto>> Create(
        ApplicationCreateDto request, CancellationToken cancellationToken)
    {
        int learnerId;
        if (User.IsInRole(KrsRoles.Learner))
        {
            var ownedLearnerId = await LearnerOwnership.FindCurrentLearnerIdAsync(
                User, _context, cancellationToken);
            if (!ownedLearnerId.HasValue) return Forbid();
            learnerId = ownedLearnerId.Value;
        }
        else if (CanReviewApplications())
        {
            learnerId = request.LearnerId ?? 0;
        }
        else
        {
            return Forbid();
        }

        var learner = await _context.Learners
            .FirstOrDefaultAsync(x => x.Id == learnerId, cancellationToken);
        if (learner is null)
            return BadRequest(new { message = "The selected learner does not exist." });

        var course = await _context.Courses
            .FirstOrDefaultAsync(x => x.Id == request.CourseId, cancellationToken);
        if (course is null || !course.IsActive)
            return BadRequest(new { message = "The selected course does not exist or is not active." });

        var applicationNumber = await GenerateApplicationNumberAsync(cancellationToken);

        var application = new LearnerApplication
        {
            ApplicationNumber = applicationNumber,
            LearnerId = learner.Id,
            CourseId = course.Id,
            ApplicantMessage = CleanOptional(request.ApplicantMessage),
            Status = ApplicationStatus.Submitted,
            DateSubmittedUtc = DateTime.UtcNow
        };

        _context.LearnerApplications.Add(application);
        await _context.SaveChangesAsync(cancellationToken);

        application.Learner = learner;
        application.Course = course;

        return CreatedAtAction(nameof(GetById),
            new { id = application.Id }, ToResponse(application));
    }

    [HttpPatch("{id:int}/status")]
    [Authorize(Policy = "ReviewApplications")]
    public async Task<ActionResult<ApplicationResponseDto>> UpdateStatus(
        int id, ApplicationStatusUpdateDto request,
        CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(request.Status))
            return BadRequest(new { message = "The application status is invalid." });

        var application = await _context.LearnerApplications
            .Include(x => x.Learner)
            .Include(x => x.Course)
            .Include(x => x.Documents)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (application is null) return NotFound();

        application.Status = request.Status;
        application.InternalNotes = CleanOptional(request.InternalNotes);
        application.DateReviewedUtc = DateTime.UtcNow;
        application.ReviewedByUserId = User.FindFirst(
            System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        await _context.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(application));
    }

    private bool CanReviewApplications() =>
        User.IsInRole(KrsRoles.SystemAdministrator) ||
        User.IsInRole(KrsRoles.TrainingCoordinator) ||
        User.IsInRole(KrsRoles.Administrator);

    private async Task<string> GenerateApplicationNumberAsync(
        CancellationToken cancellationToken)
    {
        string number;
        do
        {
            number = $"KRS-APP-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}"[..28].ToUpperInvariant();
        }
        while (await _context.LearnerApplications.AnyAsync(
            x => x.ApplicationNumber == number, cancellationToken));

        return number;
    }

    private static string? CleanOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static ApplicationResponseDto ToResponse(LearnerApplication x, bool includeInternalNotes = true) => new()
    {
        Id = x.Id,
        ApplicationNumber = x.ApplicationNumber,
        LearnerId = x.LearnerId,
        LearnerName = x.Learner is null ? null : $"{x.Learner.FirstNames} {x.Learner.Surname}",
        CourseId = x.CourseId,
        CourseTitle = x.Course?.Title,
        Status = x.Status,
        ApplicantMessage = x.ApplicantMessage,
        InternalNotes = includeInternalNotes ? x.InternalNotes : null,
        DateSubmittedUtc = x.DateSubmittedUtc,
        DateReviewedUtc = x.DateReviewedUtc,
        DocumentCount = x.Documents.Count
    };
}
