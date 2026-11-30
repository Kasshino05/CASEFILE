
using CASEFILE.Data;
using CASEFILE.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CASEFILE.Controllers;

public class CasesController : Controller
{
    private readonly AppDbContext _context;

    private static readonly string[] RelationshipTypes =
    {
        "Witness",
        "Suspect",
        "Victim",
        "Reporting Person",
        "Other"
    };

    public CasesController(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var cases = await _context.Cases
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        return View(cases);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Case newCase)
    {
        bool referenceExists = await _context.Cases
            .AnyAsync(c => c.ReferenceNumber == newCase.ReferenceNumber);

        if (referenceExists)
        {
            ModelState.AddModelError(
                nameof(newCase.ReferenceNumber),
                "This reference number already exists."
            );
        }

        if (!ModelState.IsValid)
        {
            return View(newCase);
        }

        newCase.CreatedAt = DateTime.UtcNow;

        _context.Cases.Add(newCase);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Details), new { id = newCase.Id });
    }

    public async Task<IActionResult> Details(int id)
    {
        var caseItem = await _context.Cases
            .Include(c => c.CasePeople)
                .ThenInclude(cp => cp.Person)
            .Include(c => c.Evidences)
            .Include(c => c.TimelineEvents)
            .Include(c => c.InvestigationReports)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (caseItem == null)
        {
            return NotFound();
        }

        await LoadPeopleList();

        return View(caseItem);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var caseItem = await _context.Cases.FindAsync(id);

        if (caseItem == null)
        {
            return NotFound();
        }

        return View(caseItem);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Case updatedCase)
    {
        if (id != updatedCase.Id)
        {
            return BadRequest();
        }

        bool referenceExists = await _context.Cases
            .AnyAsync(c =>
                c.ReferenceNumber == updatedCase.ReferenceNumber &&
                c.Id != id);

        if (referenceExists)
        {
            ModelState.AddModelError(
                nameof(updatedCase.ReferenceNumber),
                "This reference number already exists."
            );
        }

        if (!ModelState.IsValid)
        {
            return View(updatedCase);
        }

        var caseItem = await _context.Cases.FindAsync(id);

        if (caseItem == null)
        {
            return NotFound();
        }

        caseItem.ReferenceNumber = updatedCase.ReferenceNumber;
        caseItem.Title = updatedCase.Title;
        caseItem.Description = updatedCase.Description;
        caseItem.Status = updatedCase.Status;
        caseItem.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var caseItem = await _context.Cases.FindAsync(id);

        if (caseItem == null)
        {
            return NotFound();
        }

        _context.Cases.Remove(caseItem);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddPerson(
        int caseId,
        int personId,
        string relationship,
        string? notes)
    {
        var caseExists = await _context.Cases
            .AnyAsync(c => c.Id == caseId);

        if (!caseExists)
        {
            return NotFound();
        }

        var personExists = await _context.People
            .AnyAsync(p => p.Id == personId);

        if (!personExists)
        {
            TempData["Error"] = "The selected person could not be found.";
            return RedirectToAction(nameof(Details), new { id = caseId });
        }

        if (!RelationshipTypes.Contains(relationship))
        {
            TempData["Error"] = "Please select a valid relationship type.";
            return RedirectToAction(nameof(Details), new { id = caseId });
        }

        if (notes?.Length > 1000)
        {
            TempData["Error"] = "Association notes cannot exceed 1000 characters.";
            return RedirectToAction(nameof(Details), new { id = caseId });
        }

        bool alreadyLinked = await _context.CasePeople
            .AnyAsync(cp => cp.CaseId == caseId && cp.PersonId == personId);

        if (alreadyLinked)
        {
            TempData["Error"] = "This person is already linked to the investigation.";
            return RedirectToAction(nameof(Details), new { id = caseId });
        }

        var association = new CasePerson
        {
            CaseId = caseId,
            PersonId = personId,
            Relationship = relationship,
            Notes = notes,
            AddedAt = DateTime.UtcNow
        };

        _context.CasePeople.Add(association);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Person successfully linked to the investigation.";

        return RedirectToAction(nameof(Details), new { id = caseId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemovePerson(int caseId, int personId)
    {
        var association = await _context.CasePeople
            .FindAsync(caseId, personId);

        if (association == null)
        {
            return NotFound();
        }

        _context.CasePeople.Remove(association);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Person association removed.";

        return RedirectToAction(nameof(Details), new { id = caseId });
    }

    private async Task LoadPeopleList()
    {
        var people = await _context.People
            .OrderBy(p => p.LastName)
            .ThenBy(p => p.FirstName)
            .ToListAsync();

        ViewBag.AvailablePeople = people.Select(p =>
            new SelectListItem
            {
                Value = p.Id.ToString(),
                Text = $"{p.FirstName} {p.LastName}"
            }).ToList();
    }
}
