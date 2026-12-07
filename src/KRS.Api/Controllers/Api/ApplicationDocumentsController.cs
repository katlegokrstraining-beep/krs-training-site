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
[Route("api/applications/{applicationId:int}/documents")]
public class ApplicationDocumentsController : ControllerBase
{
    private const long MaxFileSize = 10 * 1024 * 1024;
    private static readonly HashSet<string> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".pdf", ".jpg", ".jpeg", ".png", ".docx" };

    private readonly KrsDbContext _context;
    private readonly IWebHostEnvironment _environment;

    public ApplicationDocumentsController(
        KrsDbContext context, IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ApplicationDocumentResponseDto>>> GetAll(
        int applicationId, CancellationToken cancellationToken)
    {
        if (!await CanAccessApplicationAsync(applicationId, cancellationToken))
            return NotFound(new { message = "The application was not found." });

        if (!await _context.LearnerApplications.AnyAsync(
            x => x.Id == applicationId, cancellationToken))
            return NotFound(new { message = "The application was not found." });

        var documents = await _context.ApplicationDocuments.AsNoTracking()
            .Where(x => x.LearnerApplicationId == applicationId)
            .OrderByDescending(x => x.UploadedUtc)
            .ToListAsync(cancellationToken);

        return Ok(documents.Select(ToResponse));
    }

    [HttpPost]
    [RequestSizeLimit(MaxFileSize + 1024 * 1024)]
    [ProducesResponseType(typeof(ApplicationDocumentResponseDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApplicationDocumentResponseDto>> Upload(
        int applicationId, [FromForm] DocumentUploadDto request,
        CancellationToken cancellationToken)
    {
        if (!await CanAccessApplicationAsync(applicationId, cancellationToken))
            return NotFound(new { message = "The application was not found." });

        var applicationExists = await _context.LearnerApplications.AnyAsync(
            x => x.Id == applicationId, cancellationToken);
        if (!applicationExists)
            return NotFound(new { message = "The application was not found." });

        if (request.File is null || request.File.Length == 0)
            return BadRequest(new { message = "Please select a file to upload." });

        if (request.File.Length > MaxFileSize)
            return BadRequest(new { message = "The maximum file size is 10 MB." });

        var documentType = request.DocumentType.Trim();
        var allowedTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "IdentityDocument", "Qualification", "CV", "ProofOfAddress", "Other"
        };

        if (!allowedTypes.Contains(documentType))
            return BadRequest(new { message = "Document type must be IdentityDocument, Qualification, CV, ProofOfAddress or Other." });

        var extension = Path.GetExtension(request.File.FileName);
        if (!AllowedExtensions.Contains(extension))
            return BadRequest(new { message = "Allowed file formats are PDF, JPG, JPEG, PNG and DOCX." });

        if (!await HasValidSignatureAsync(request.File, extension, cancellationToken))
            return BadRequest(new { message = "The uploaded file does not match its file extension or is not a supported file." });

        var safeOriginalName = Path.GetFileName(request.File.FileName);
        var storedName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var relativeFolder = Path.Combine("applications", applicationId.ToString());
        var storageRoot = Path.Combine(_environment.ContentRootPath, "App_Data", "KrsDocuments");
        var targetFolder = Path.Combine(storageRoot, relativeFolder);
        Directory.CreateDirectory(targetFolder);

        var targetPath = Path.GetFullPath(Path.Combine(targetFolder, storedName));
        await using (var stream = new FileStream(targetPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await request.File.CopyToAsync(stream, cancellationToken);
        }

        var document = new ApplicationDocument
        {
            LearnerApplicationId = applicationId,
            DocumentType = documentType,
            OriginalFileName = safeOriginalName,
            StoredFileName = storedName,
            ContentType = GetSafeContentType(extension),
            FileSizeBytes = request.File.Length,
            StoragePath = Path.Combine(relativeFolder, storedName),
            UploadedUtc = DateTime.UtcNow
        };

        try
        {
            _context.ApplicationDocuments.Add(document);
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            System.IO.File.Delete(targetPath);
            throw;
        }

        return CreatedAtAction(nameof(GetAll), new { applicationId },
            ToResponse(document));
    }

    [HttpGet("{documentId:int}/download")]
    public async Task<IActionResult> Download(
        int applicationId, int documentId, CancellationToken cancellationToken)
    {
        if (!await CanAccessApplicationAsync(applicationId, cancellationToken))
            return NotFound();

        var document = await _context.ApplicationDocuments.AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Id == documentId && x.LearnerApplicationId == applicationId,
                cancellationToken);

        if (document is null) return NotFound();

        var storageRoot = Path.GetFullPath(
            Path.Combine(_environment.ContentRootPath, "App_Data", "KrsDocuments"));
        var filePath = Path.GetFullPath(Path.Combine(storageRoot, document.StoragePath));

        if (!filePath.StartsWith(storageRoot + Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase) || !System.IO.File.Exists(filePath))
            return NotFound(new { message = "The document file could not be found." });

        var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        return File(stream, document.ContentType, document.OriginalFileName);
    }

    [HttpDelete("{documentId:int}")]
    public async Task<IActionResult> Delete(
        int applicationId, int documentId, CancellationToken cancellationToken)
    {
        if (!await CanAccessApplicationAsync(applicationId, cancellationToken))
            return NotFound();

        var document = await _context.ApplicationDocuments.FirstOrDefaultAsync(
            x => x.Id == documentId && x.LearnerApplicationId == applicationId,
            cancellationToken);

        if (document is null) return NotFound();

        var storageRoot = Path.GetFullPath(
            Path.Combine(_environment.ContentRootPath, "App_Data", "KrsDocuments"));
        var filePath = Path.GetFullPath(Path.Combine(storageRoot, document.StoragePath));

        if (filePath.StartsWith(storageRoot + Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase) && System.IO.File.Exists(filePath))
            System.IO.File.Delete(filePath);

        _context.ApplicationDocuments.Remove(document);
        await _context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private async Task<bool> CanAccessApplicationAsync(
        int applicationId, CancellationToken cancellationToken)
    {
        if (User.IsInRole(KrsRoles.Learner))
        {
            return await LearnerOwnership.OwnsApplicationAsync(
                User, _context, applicationId, cancellationToken);
        }

        return User.IsInRole(KrsRoles.SystemAdministrator) ||
               User.IsInRole(KrsRoles.TrainingCoordinator) ||
               User.IsInRole(KrsRoles.Administrator);
    }

    private static async Task<bool> HasValidSignatureAsync(
        IFormFile file, string extension, CancellationToken cancellationToken)
    {
        var header = new byte[8];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAsync(header.AsMemory(0, header.Length), cancellationToken);

        return extension.ToLowerInvariant() switch
        {
            ".pdf" => read >= 5 && header[0] == 0x25 && header[1] == 0x50 &&
                      header[2] == 0x44 && header[3] == 0x46 && header[4] == 0x2D,
            ".jpg" or ".jpeg" => read >= 3 && header[0] == 0xFF &&
                                 header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => read >= 8 && header.SequenceEqual(
                new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            ".docx" => read >= 4 && header[0] == 0x50 && header[1] == 0x4B &&
                       header[2] == 0x03 && header[3] == 0x04,
            _ => false
        };
    }

    private static string GetSafeContentType(string extension) =>
        extension.ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            _ => "application/octet-stream"
        };

    private static ApplicationDocumentResponseDto ToResponse(ApplicationDocument x) => new()
    {
        Id = x.Id,
        LearnerApplicationId = x.LearnerApplicationId,
        DocumentType = x.DocumentType,
        OriginalFileName = x.OriginalFileName,
        ContentType = x.ContentType,
        FileSizeBytes = x.FileSizeBytes,
        UploadedUtc = x.UploadedUtc
    };
}
