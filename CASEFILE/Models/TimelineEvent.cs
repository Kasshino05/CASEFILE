using System.ComponentModel.DataAnnotations;

namespace CASEFILE.Models;

public class TimelineEvent
{
    public int Id { get; set; }

    [Required]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(3000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string Category { get; set; } = string.Empty;

    public DateTime EventDate { get; set; } = DateTime.UtcNow;

    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;

    [StringLength(100)]
    public string? RecordedBy { get; set; }

    [StringLength(2000)]
    public string? Notes { get; set; }

    public int CaseId { get; set; }

    public Case Case { get; set; } = null!;
}