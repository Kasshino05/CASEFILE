using CASEFILE.Models;
using Microsoft.EntityFrameworkCore;

namespace CASEFILE.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Case> Cases => Set<Case>();
    public DbSet<Person> People => Set<Person>();
    public DbSet<CasePerson> CasePeople => Set<CasePerson>();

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
    }
}