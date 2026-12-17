using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeknikServis.Data;
namespace TeknikServis.Controllers;

public class HomeController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.Low = await db.Parts.CountAsync(p => p.Stock <= p.MinStock);
        return View(await db.Tickets.Include(t => t.Device!).ThenInclude(d => d.Customer)
            .OrderByDescending(t => t.CreatedAt).ToListAsync());
    }
}