using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CASEFILE.Models;

public class InvestigationReport
{
    public int Id { get; set; }

    [Required]
    [StringLength(40)]
    public string ReportNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string ReportType { get; set; } = "Investigation Report";

    [Required]
    [StringLength(5000)]
    [Column(TypeName = "longtext")]
    public string ExecutiveSummary { get; set; } = string.Empty;

    [Required]
    [StringLength(10000)]
    [Column(TypeName = "longtext")]
    public string Findings { get; set; } = string.Empty;

    [StringLength(5000)]
    [Column(TypeName = "longtext")]
    public string? Conclusion { get; set; }

    [StringLength(5000)]
    [Column(TypeName = "longtext")]
    public string? Recommendations { get; set; }

    [Required]
    [StringLength(100)]
    public string Author { get; set; } = string.Empty;

    [Required]
    [StringLength(20)]
    public string Status { get; set; } = "Draft";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public int CaseId { get; set; }

    public Case Case { get; set; } = null!;
}