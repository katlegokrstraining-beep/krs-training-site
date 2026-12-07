using KRS.Api.Authorization;
using KRS.Api.Data;
using KRS.Api.DTOs;
using KRS.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KRS.Api.Controllers.Api;

[ApiController]
[Authorize]
[Route("api/learners")]
public class LearnersController : ControllerBase
{
    private readonly KrsDbContext _context;

    public LearnersController(KrsDbContext context) => _context = context;

    [HttpGet]
    [Authorize(Policy = "ManageLearners")]
    [ProducesResponseType(typeof(IEnumerable<LearnerResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<LearnerResponseDto>>> GetAll(
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _context.Learners.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x =>
                x.LearnerNumber.Contains(term) ||
                x.FirstNames.Contains(term) ||
                x.Surname.Contains(term) ||
                (x.EmailAddress != null && x.EmailAddress.Contains(term)) ||
                (x.IdentificationOrPassportNumber != null &&
                 x.IdentificationOrPassportNumber.Contains(term)));
        }

        var learners = await query
            .OrderBy(x => x.Surname)
            .ThenBy(x => x.FirstNames)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return Ok(learners.Select(ToResponse));
    }

    [HttpGet("me")]
    [Authorize(Roles = KrsRoles.Learner)]
    public async Task<ActionResult<LearnerResponseDto>> GetMyProfile(
        CancellationToken cancellationToken)
    {
        var learnerId = await LearnerOwnership.FindCurrentLearnerIdAsync(
            User, _context, cancellationToken);

        if (!learnerId.HasValue) return NotFound();

        var learner = await _context.Learners.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == learnerId.Value, cancellationToken);

        return learner is null ? NotFound() : Ok(ToResponse(learner));
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(LearnerResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LearnerResponseDto>> GetById(
        int id, CancellationToken cancellationToken)
    {
        if (User.IsInRole(KrsRoles.Learner))
        {
            var ownedLearnerId = await LearnerOwnership.FindCurrentLearnerIdAsync(
                User, _context, cancellationToken);
            if (ownedLearnerId != id) return Forbid();
        }
        else if (!User.IsInRole(KrsRoles.SystemAdministrator) &&
                 !User.IsInRole(KrsRoles.TrainingCoordinator) &&
                 !User.IsInRole(KrsRoles.Administrator))
        {
            return Forbid();
        }

        var learner = await _context.Learners.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return learner is null ? NotFound() : Ok(ToResponse(learner));
    }

    [HttpPost]
    [Authorize(Policy = "ManageLearners")]
    [ProducesResponseType(typeof(LearnerResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LearnerResponseDto>> Create(
        LearnerCreateDto request, CancellationToken cancellationToken)
    {
        var learnerNumber = request.LearnerNumber.Trim();
        var identityNumber = CleanOptional(request.IdentificationOrPassportNumber);

        if (await _context.Learners.AnyAsync(
            x => x.LearnerNumber == learnerNumber, cancellationToken))
            return Conflict(new { message = "This learner number is already registered." });

        if (identityNumber is not null && await _context.Learners.AnyAsync(
            x => x.IdentificationOrPassportNumber == identityNumber, cancellationToken))
            return Conflict(new { message = "This identification or passport number is already registered." });

        if (!Enum.IsDefined(request.Status))
            return BadRequest(new { message = "The learner status is invalid." });

        var learner = new Learner
        {
            LearnerNumber = learnerNumber,
            FirstNames = request.FirstNames.Trim(),
            Surname = request.Surname.Trim(),
            IdentificationOrPassportNumber = identityNumber,
            DateOfBirth = request.DateOfBirth,
            Gender = CleanOptional(request.Gender),
            Citizenship = CleanOptional(request.Citizenship),
            EmailAddress = CleanOptional(request.EmailAddress),
            MobileNumber = CleanOptional(request.MobileNumber),
            AlternativeMobileNumber = CleanOptional(request.AlternativeMobileNumber),
            PhysicalAddress = CleanOptional(request.PhysicalAddress),
            Province = CleanOptional(request.Province),
            PostalCode = CleanOptional(request.PostalCode),
            HighestQualification = CleanOptional(request.HighestQualification),
            FieldOfStudy = CleanOptional(request.FieldOfStudy),
            Status = request.Status,
            PopiaConsent = request.PopiaConsent,
            PopiaConsentDateUtc = request.PopiaConsent ? DateTime.UtcNow : null
        };

        _context.Learners.Add(learner);
        await _context.SaveChangesAsync(cancellationToken);

        var response = ToResponse(learner);
        return CreatedAtAction(nameof(GetById), new { id = learner.Id }, response);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "ManageLearners")]
    [ProducesResponseType(typeof(LearnerResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LearnerResponseDto>> Update(
        int id, LearnerUpdateDto request, CancellationToken cancellationToken)
    {
        var learner = await _context.Learners
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (learner is null) return NotFound();

        var learnerNumber = request.LearnerNumber.Trim();
        var identityNumber = CleanOptional(request.IdentificationOrPassportNumber);

        if (await _context.Learners.AnyAsync(
            x => x.Id != id && x.LearnerNumber == learnerNumber, cancellationToken))
            return Conflict(new { message = "This learner number is already registered." });

        if (identityNumber is not null && await _context.Learners.AnyAsync(
            x => x.Id != id && x.IdentificationOrPassportNumber == identityNumber,
            cancellationToken))
            return Conflict(new { message = "This identification or passport number is already registered." });

        if (!Enum.IsDefined(request.Status))
            return BadRequest(new { message = "The learner status is invalid." });

        learner.LearnerNumber = learnerNumber;
        learner.FirstNames = request.FirstNames.Trim();
        learner.Surname = request.Surname.Trim();
        learner.IdentificationOrPassportNumber = identityNumber;
        learner.DateOfBirth = request.DateOfBirth;
        learner.Gender = CleanOptional(request.Gender);
        learner.Citizenship = CleanOptional(request.Citizenship);
        learner.EmailAddress = CleanOptional(request.EmailAddress);
        learner.MobileNumber = CleanOptional(request.MobileNumber);
        learner.AlternativeMobileNumber = CleanOptional(request.AlternativeMobileNumber);
        learner.PhysicalAddress = CleanOptional(request.PhysicalAddress);
        learner.Province = CleanOptional(request.Province);
        learner.PostalCode = CleanOptional(request.PostalCode);
        learner.HighestQualification = CleanOptional(request.HighestQualification);
        learner.FieldOfStudy = CleanOptional(request.FieldOfStudy);
        learner.Status = request.Status;

        if (request.PopiaConsent && !learner.PopiaConsent)
            learner.PopiaConsentDateUtc = DateTime.UtcNow;
        else if (!request.PopiaConsent)
            learner.PopiaConsentDateUtc = null;

        learner.PopiaConsent = request.PopiaConsent;
        learner.DateUpdatedUtc = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(learner));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "SystemAdministratorsOnly")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var learner = await _context.Learners
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (learner is null) return NotFound();

        _context.Learners.Remove(learner);
        await _context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static string? CleanOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static LearnerResponseDto ToResponse(Learner x) => new()
    {
        Id = x.Id,
        LearnerNumber = x.LearnerNumber,
        FirstNames = x.FirstNames,
        Surname = x.Surname,
        IdentificationOrPassportNumber = x.IdentificationOrPassportNumber,
        DateOfBirth = x.DateOfBirth,
        Gender = x.Gender,
        Citizenship = x.Citizenship,
        EmailAddress = x.EmailAddress,
        MobileNumber = x.MobileNumber,
        AlternativeMobileNumber = x.AlternativeMobileNumber,
        PhysicalAddress = x.PhysicalAddress,
        Province = x.Province,
        PostalCode = x.PostalCode,
        HighestQualification = x.HighestQualification,
        FieldOfStudy = x.FieldOfStudy,
        Status = x.Status,
        PopiaConsent = x.PopiaConsent,
        PopiaConsentDateUtc = x.PopiaConsentDateUtc,
        DateCreatedUtc = x.DateCreatedUtc,
        DateUpdatedUtc = x.DateUpdatedUtc
    };
}
