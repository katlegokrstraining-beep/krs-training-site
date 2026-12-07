using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace KRS.Api.DTOs;

public class DocumentUploadDto
{
    [Required, StringLength(40)]
    public string DocumentType { get; set; } = string.Empty;

    [Required]
    public IFormFile? File { get; set; }
}
