using System.ComponentModel.DataAnnotations;

namespace CASEFILE.Models;

public class CasePerson
{
    public int CaseId { get; set; }

    public Case Case { get; set; } = null!;

    public int PersonId { get; set; }

    public Person Person { get; set; } = null!;

    [Required]
    [StringLength(50)]
    public string Relationship { get; set; } = "Unknown";

    [StringLength(1000)]
    public string? Notes { get; set; }

    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}