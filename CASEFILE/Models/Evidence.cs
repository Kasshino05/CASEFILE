using System.ComponentModel.DataAnnotations;

namespace CASEFILE.Models;

public class Evidence
{
    public int Id { get; set; }

    [Required]
    [StringLength(40)]
    public string EvidenceNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    public int CaseId { get; set; }

    public Case Case { get; set; } = null!;

    [StringLength(255)]
    public string? OriginalFileName { get; set; }

    [StringLength(255)]
    public string? StoredFileName { get; set; }

    [StringLength(100)]
    public string? ContentType { get; set; }

    public long? FileSizeBytes { get; set; }

    [StringLength(64)]
    public string? Sha256Hash { get; set; }

    [Range(
        typeof(DateTime),
        "1900-01-01",
        "9999-12-31",
        ErrorMessage = "Please enter a valid collection date."
    )]
    public DateTime CollectedAt { get; set; } = DateTime.UtcNow;

    public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;

    [StringLength(2000)]
    public string? Notes { get; set; }
}