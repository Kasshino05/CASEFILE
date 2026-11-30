using System.ComponentModel.DataAnnotations;

namespace CASEFILE.Models;

public class Case
{
    public int Id { get; set; }

    [Required]
    [StringLength(30)]
    public string ReferenceNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    [Required]
    [StringLength(30)]
    public string Status { get; set; } = "Open";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public ICollection<CasePerson> CasePeople { get; set; }
        = new List<CasePerson>();

    public ICollection<Evidence> Evidences { get; set; }
        = new List<Evidence>();

    public ICollection<TimelineEvent> TimelineEvents { get; set; }
        = new List<TimelineEvent>();

    public ICollection<InvestigationReport> InvestigationReports { get; set; }
        = new List<InvestigationReport>();
}