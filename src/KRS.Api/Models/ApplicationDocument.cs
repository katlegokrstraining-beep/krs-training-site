using System.ComponentModel.DataAnnotations;

namespace KRS.Api.Models;

/// <summary>
/// Metadata for a document stored outside the public web root.
/// The physical storage path is never returned to API clients.
/// </summary>
public class ApplicationDocument
{
    public int Id { get; set; }

    [Required]
    public int LearnerApplicationId { get; set; }
    public LearnerApplication? LearnerApplication { get; set; }

    [Required, StringLength(40)]
    public string DocumentType { get; set; } = string.Empty;

    [Required, StringLength(255)]
    public string OriginalFileName { get; set; } = string.Empty;

    [Required, StringLength(255)]
    public string StoredFileName { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string ContentType { get; set; } = string.Empty;

    public long FileSizeBytes { get; set; }

    [Required, StringLength(1000)]
    public string StoragePath { get; set; } = string.Empty;

    public DateTime UploadedUtc { get; set; } = DateTime.UtcNow;
}
