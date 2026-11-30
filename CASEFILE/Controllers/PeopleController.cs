
using CASEFILE.Data;
using CASEFILE.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CASEFILE.Controllers;

[Authorize(Policy = "InvestigatorAccess")]
public class PeopleController : Controller
{
    private readonly AppDbContext _context;

    public PeopleController(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var people = await _context.People
            .AsNoTracking()
            .OrderBy(p => p.LastName)
            .ThenBy(p => p.FirstName)
            .ToListAsync();

        return View(people);
    }

    public async Task<IActionResult> Details(int id)
    {
        var person = await _context.People
            .AsNoTracking()
            .Include(p => p.CasePeople)
                .ThenInclude(cp => cp.Case)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (person == null)
        {
            return NotFound();
        }

        return View(person);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("FirstName,LastName,Alias,Email,Phone,Occupation,Notes")]
        Person person)
    {
        if (!ModelState.IsValid)
        {
            return View(person);
        }

        person.CreatedAt = DateTime.UtcNow;

        _context.People.Add(person);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Person successfully registered.";

        return RedirectToAction(nameof(Details), new { id = person.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var person = await _context.People.FindAsync(id);

        if (person == null)
        {
            return NotFound();
        }

        return View(person);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,FirstName,LastName,Alias,Email,Phone,Occupation,Notes")]
        Person updatedPerson)
    {
        if (id != updatedPerson.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(updatedPerson);
        }

        var person = await _context.People.FindAsync(id);

        if (person == null)
        {
            return NotFound();
        }

        person.FirstName = updatedPerson.FirstName;
        person.LastName = updatedPerson.LastName;
        person.Alias = updatedPerson.Alias;
        person.Email = updatedPerson.Email;
        person.Phone = updatedPerson.Phone;
        person.Occupation = updatedPerson.Occupation;
        person.Notes = updatedPerson.Notes;
        person.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        TempData["Success"] = "Person successfully updated.";

        return RedirectToAction(nameof(Details), new { id = person.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var person = await _context.People.FindAsync(id);

        if (person == null)
        {
            return NotFound();
        }

        bool hasAssociations = await _context.CasePeople
            .AnyAsync(cp => cp.PersonId == id);

        if (hasAssociations)
        {
            TempData["Error"] =
                "This person cannot be deleted while linked to an investigation. Remove their investigation associations first.";

            return RedirectToAction(nameof(Details), new { id });
        }

        _context.People.Remove(person);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Person successfully deleted.";

        return RedirectToAction(nameof(Index));
    }
}
