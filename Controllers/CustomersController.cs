using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeknikServis.Data;
using TeknikServis.Models;

namespace TeknikServis.Controllers
{
    public class CustomersController(AppDbContext db) : Controller
    {
        // Listeleme
        public async Task<IActionResult> Index() =>
            View(await db.Customers.OrderBy(c => c.FullName).ToListAsync());

        // Boş formu gösterir
        public IActionResult Create() => View();

        // Formdan gelen veriyi kaydeder
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Customer customer)
        {
            if (!ModelState.IsValid) return View(customer);
            db.Customers.Add(customer);
            await db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
    }
}