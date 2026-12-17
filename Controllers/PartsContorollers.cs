using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeknikServis.Data;
using TeknikServis.Models;
namespace TeknikServis.Controllers;

public class PartsController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index() =>
        View(await db.Parts.OrderBy(p => p.Name).ToListAsync());

    public IActionResult Create() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Stock,MinStock,UnitPrice")] Part part)
    {
        if (!ModelState.IsValid) return View(part);
        db.Parts.Add(part);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Restock(int id, int amount)
    {
        if (amount < 1 || amount > 10000) return BadRequest();
        await db.Parts.Where(p => p.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, p => p.Stock + amount));
        return RedirectToAction(nameof(Index));
    }
}