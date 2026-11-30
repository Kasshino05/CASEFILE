
using CASEFILE.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CASEFILE.Data;

public class AppDbContext : IdentityDbContext<IdentityUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Case> Cases => Set<Case>();
    public DbSet<Person> People => Set<Person>();
    public DbSet<CasePerson> CasePeople => Set<CasePerson>();
    public DbSet<Evidence> Evidence => Set<Evidence>();
    public DbSet<TimelineEvent> TimelineEvents => Set<TimelineEvent>();
    public DbSet<InvestigationReport> InvestigationReports => Set<InvestigationReport>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<CasePerson>()
            .HasKey(cp => new { cp.CaseId, cp.PersonId });

        modelBuilder.Entity<CasePerson>()
            .HasOne(cp => cp.Case)
            .WithMany(c => c.CasePeople)
            .HasForeignKey(cp => cp.CaseId);

        modelBuilder.Entity<CasePerson>()
            .HasOne(cp => cp.Person)
            .WithMany(p => p.CasePeople)
            .HasForeignKey(cp => cp.PersonId);

        modelBuilder.Entity<Evidence>()
            .HasOne(e => e.Case)
            .WithMany(c => c.Evidences)
            .HasForeignKey(e => e.CaseId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TimelineEvent>()
            .HasOne(t => t.Case)
            .WithMany(c => c.TimelineEvents)
            .HasForeignKey(t => t.CaseId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<InvestigationReport>()
            .HasOne(r => r.Case)
            .WithMany(c => c.InvestigationReports)
            .HasForeignKey(r => r.CaseId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<InvestigationReport>()
            .HasIndex(r => r.ReportNumber)
            .IsUnique();
    }
}
