using KRS.Api.Authorization;
using KRS.Api.Data;
using KRS.Api.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KRS.Api.Controllers.Api;

[ApiController]
[Authorize(Policy = "ManageLearners")]
[Route("api/admin/learner-overview")]
public class AdminLearnerOverviewController : ControllerBase
{
    private readonly KrsDbContext _context;

    public AdminLearnerOverviewController(KrsDbContext context) => _context = context;

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var learners = _context.Learners.AsNoTracking();
        var applications = _context.LearnerApplications.AsNoTracking();

        var totalLearners = await learners.CountAsync(cancellationToken);
        var statusCounts = await learners
            .GroupBy(x => x.Status)
            .Select(g => new { status = g.Key.ToString(), count = g.Count() })
            .ToListAsync(cancellationToken);

        var applicationCounts = await applications
            .GroupBy(x => x.Status)
            .Select(g => new { status = g.Key.ToString(), count = g.Count() })
            .ToListAsync(cancellationToken);

        var programmeCounts = await applications
            .Join(_context.Courses.AsNoTracking(),
                application => application.CourseId,
                course => course.Id,
                (application, course) => new { application.LearnerId, course.ProgrammeType })
            .Distinct()
            .GroupBy(x => x.ProgrammeType)
            .Select(g => new { programmeType = g.Key.ToString(), count = g.Count() })
            .ToListAsync(cancellationToken);

        var learnersWithApplications = await applications
            .Select(x => x.LearnerId)
            .Distinct()
            .CountAsync(cancellationToken);

        var recentRegistrations = await learners
            .OrderByDescending(x => x.DateCreatedUtc)
            .ThenByDescending(x => x.Id)
            .Take(10)
            .Select(x => new
            {
                x.Id,
                x.LearnerNumber,
                fullName = x.FirstNames + " " + x.Surname,
                x.EmailAddress,
                x.Status,
                x.DateCreatedUtc
            })
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            generatedAtUtc = DateTime.UtcNow,
            totalLearners,
            activeLearners = statusCounts.Where(x => x.status == LearnerStatus.Active.ToString()).Sum(x => x.count),
            inactiveLearners = statusCounts.Where(x => x.status == LearnerStatus.Inactive.ToString()).Sum(x => x.count),
            applicantLearners = statusCounts.Where(x => x.status == LearnerStatus.Applicant.ToString()).Sum(x => x.count),
            completedLearners = statusCounts.Where(x => x.status == LearnerStatus.Completed.ToString()).Sum(x => x.count),
            learnersWithoutApplications = totalLearners - learnersWithApplications,
            learnerStatuses = statusCounts,
            applicationStatuses = applicationCounts,
            programmeBreakdown = programmeCounts,
            recentRegistrations
        });
    }
}
