using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeknikServis.Data;
using TeknikServis.Models;
namespace TeknikServis.Controllers;

public class TicketsController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? q, TicketStatus? status)
    {
        var query = db.Tickets.Include(t => t.Device!).ThenInclude(d => d.Customer).AsQueryable();
        if (status != null) query = query.Where(t => t.Status == status);
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(t => t.Problem.Contains(q) || t.Device!.Brand.Contains(q)
                || t.Device!.Model.Contains(q) || t.Device!.Customer!.FullName.Contains(q));
        ViewBag.Q = q;
        ViewBag.Status = status;
        return View(await query.OrderByDescending(t => t.CreatedAt).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var ticket = await db.Tickets.Include(t => t.Device!).ThenInclude(d => d.Customer)
            .Include(t => t.History).FirstOrDefaultAsync(t => t.Id == id);
        if (ticket is null) return NotFound();
        ViewBag.Used = await db.TicketParts.Include(x => x.Part)
            .Where(x => x.ServiceTicketId == id).ToListAsync();
        ViewBag.Parts = await db.Parts.Where(p => p.Stock > 0).OrderBy(p => p.Name).ToListAsync();
        return View(ticket);
    }

    public async Task<IActionResult> Create()
    {
        ViewBag.Customers = await db.Customers.OrderBy(c => c.FullName).ToListAsync();
        return View(new NewTicket());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(NewTicket input)
    {
        if (!ModelState.IsValid) return await Create();
        db.Tickets.Add(new ServiceTicket
        {
            Problem = input.Problem,
            Device = new Device
            {
                CustomerId = input.CustomerId,
                Brand = input.Brand,
                Model = input.Model,
                SerialNumber = input.SerialNumber
            },
            History = [new TicketHistory { Note = "Kayıt açıldı", ChangedBy = User.Identity!.Name! }]
        });
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, TicketStatus status, string? note)
    {
        var ticket = await db.Tickets.Include(t => t.History).FirstOrDefaultAsync(t => t.Id == id);
        if (ticket is null) return NotFound();
        if (!Enum.IsDefined(status) || note?.Length > 300) return BadRequest();
        ticket.Status = status;
        ticket.History.Add(new TicketHistory { Status = status, Note = note, ChangedBy = User.Identity!.Name! });
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddPart(int id, int partId, int quantity)
    {
        if (quantity < 1 || quantity > 100) return BadRequest();
        var part = await db.Parts.AsNoTracking().FirstOrDefaultAsync(p => p.Id == partId);
        if (part is null || !await db.Tickets.AnyAsync(t => t.Id == id)) return NotFound();

        await using var tx = await db.Database.BeginTransactionAsync();
        var updated = await db.Parts.Where(p => p.Id == partId && p.Stock >= quantity)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, p => p.Stock - quantity));
        if (updated == 0) return BadRequest("Stok yetersiz.");

        db.TicketParts.Add(new TicketPart
        {
            ServiceTicketId = id,
            PartId = partId,
            Quantity = quantity,
            UnitPrice = part.UnitPrice
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return RedirectToAction(nameof(Details), new { id });
    }
}