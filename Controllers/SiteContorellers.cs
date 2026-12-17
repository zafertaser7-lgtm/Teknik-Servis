
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TeknikServis.Data;
using TeknikServis.Models;

namespace TeknikServis.Controllers;

public class SiteController(AppDbContext db) : Controller
{
    [AllowAnonymous]
    public IActionResult Index() => View();

    [AllowAnonymous]
    public IActionResult Hakkimizda() => View();

    [AllowAnonymous]
    public IActionResult Tesekkurler() => View();

    // Randevu ekranı
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Randevu()
    {
        await LoadEmployeesAsync();

        return View(new AppointmentCreateViewModel
        {
            AppointmentDate = DateTime.Today.AddDays(1)
        });
    }

    // Randevu oluşturma
    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Randevu(
        AppointmentCreateViewModel model,
        string? website)
    {
        // Bot kontrolü
        if (!string.IsNullOrWhiteSpace(website))
            return RedirectToAction(nameof(Tesekkurler));

        // Tarih kontrolü
        if (model.AppointmentDate.HasValue)
        {
            var date = model.AppointmentDate.Value.Date;

            if (date < DateTime.Today ||
                date > DateTime.Today.AddDays(60))
            {
                ModelState.AddModelError(
                    nameof(model.AppointmentDate),
                    "Randevu tarihi bugünden itibaren 60 gün içinde olmalıdır.");
            }
        }

        if (!ModelState.IsValid)
        {
            await LoadEmployeesAsync(model.EmployeeId);
            return View(model);
        }

        var appointmentDate = model.AppointmentDate!.Value.Date;
        var startAt = appointmentDate.AddHours(model.StartHour!.Value);
        var endAt = startAt.AddHours(1);

        // Aynı gün geçmiş saate randevu verilmesin
        if (startAt <= DateTime.Now)
        {
            ModelState.AddModelError(
                nameof(model.StartHour),
                "Geçmiş bir saate randevu alamazsınız.");

            await LoadEmployeesAsync(model.EmployeeId);
            return View(model);
        }

        // Çalışanın mevcut ve aktif olduğunu kontrol et
        var employee = await db.Employees
            .FirstOrDefaultAsync(e =>
                e.Id == model.EmployeeId && e.IsActive);

        if (employee == null)
        {
            ModelState.AddModelError(
                nameof(model.EmployeeId),
                "Seçilen çalışan bulunamadı.");

            await LoadEmployeesAsync(model.EmployeeId);
            return View(model);
        }

        // Saatin hâlâ müsait olup olmadığını kontrol et
        var availableHours = await GetAvailableHoursAsync(
            employee.Id,
            appointmentDate);

        if (!availableHours.Contains(model.StartHour.Value))
        {
            ModelState.AddModelError(
                nameof(model.StartHour),
                "Bu saat başka bir müşteri tarafından alındı. Lütfen başka saat seçin.");

            await LoadEmployeesAsync(model.EmployeeId);
            return View(model);
        }

        var appointment = new Appointment
        {
            FullName = model.FullName.Trim(),
            Phone = model.Phone.Trim(),
            DeviceInfo = model.DeviceInfo.Trim(),
            Problem = model.Problem.Trim(),
            EmployeeId = employee.Id,
            PreferredDate = appointmentDate,
            StartAt = startAt,
            EndAt = endAt,
            Status = AppointmentStatus.Bekliyor,
            CreatedAt = DateTime.Now
        };

        db.Appointments.Add(appointment);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Aynı anda başka bir müşteri aynı saati almış olabilir.
            // Veritabanındaki benzersiz indeks de bu durumu engeller.
            ModelState.AddModelError(
                nameof(model.StartHour),
                "Bu saat az önce başka bir müşteri tarafından alındı. Lütfen başka saat seçin.");

            await LoadEmployeesAsync(model.EmployeeId);
            return View(model);
        }

        // Müşteri yönetim paneline değil teşekkür sayfasına döner.
        return RedirectToAction(nameof(Tesekkurler));
    }

    // AJAX: Çalışan ve tarihe göre müsait saatleri getir
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> MusaitSaatler(
        int employeeId,
        DateTime date)
    {
        date = date.Date;

        if (date < DateTime.Today ||
            date > DateTime.Today.AddDays(60))
        {
            return BadRequest("Geçersiz randevu tarihi.");
        }

        var employeeExists = await db.Employees
            .AnyAsync(e => e.Id == employeeId && e.IsActive);

        if (!employeeExists)
            return NotFound("Çalışan bulunamadı.");

        var hours = await GetAvailableHoursAsync(employeeId, date);

        return Json(hours);
    }

    // Yönetici ve personel randevu listesi
    [HttpGet]
    [Authorize(Roles = "Admin,Personel")]
    public async Task<IActionResult> Randevular()
    {
        var appointments = await db.Appointments
            .AsNoTracking()
            .Include(a => a.Employee)
            .OrderBy(a => a.StartAt ?? a.PreferredDate)
            .ToListAsync();

        return View(appointments);
    }

    // Yönetici randevuyu onaylar veya ret notuyla reddeder
    [HttpPost]
    [Authorize(Roles = "Admin,Personel")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(
        int id,
        AppointmentStatus status,
        string? adminNote)
    {
        if (status != AppointmentStatus.Onaylandi &&
            status != AppointmentStatus.Reddedildi)
        {
            return BadRequest("Geçersiz randevu durumu.");
        }

        var appointment = await db.Appointments
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null)
            return NotFound();

        // Daha önce işlem görmüş randevu tekrar işleme alınmasın.
        if (appointment.Status != AppointmentStatus.Bekliyor)
        {
            TempData["RandevuMesaji"] =
                "Bu randevu daha önce işleme alınmış.";

            return RedirectToAction(nameof(Randevular));
        }

        if (status == AppointmentStatus.Reddedildi &&
            string.IsNullOrWhiteSpace(adminNote))
        {
            TempData["RandevuMesaji"] =
                "Randevuyu reddetmek için müşteriye açıklama yazmalısınız.";

            return RedirectToAction(nameof(Randevular));
        }

        // Onaylamadan önce çakışma kontrolü
        if (status == AppointmentStatus.Onaylandi &&
            appointment.EmployeeId.HasValue &&
            appointment.StartAt.HasValue &&
            appointment.EndAt.HasValue)
        {
            var conflict = await db.Appointments.AnyAsync(a =>
                a.Id != appointment.Id &&
                a.EmployeeId == appointment.EmployeeId &&
                a.StartAt.HasValue &&
                a.EndAt.HasValue &&
                a.Status != AppointmentStatus.Iptal &&
                a.Status != AppointmentStatus.Reddedildi &&
                a.StartAt.Value < appointment.EndAt.Value &&
                a.EndAt.Value > appointment.StartAt.Value);

            if (conflict)
            {
                TempData["RandevuMesaji"] =
                    "Bu saat için başka bir aktif randevu bulunuyor.";

                return RedirectToAction(nameof(Randevular));
            }
        }

        appointment.Status = status;

        appointment.AdminNote =
            status == AppointmentStatus.Reddedildi
                ? adminNote!.Trim()
                : null;

        await db.SaveChangesAsync();

        TempData["RandevuMesaji"] =
            status == AppointmentStatus.Onaylandi
                ? "Randevu başarıyla onaylandı."
                : "Randevu reddedildi ve müşteriye açıklama kaydedildi.";

        return RedirectToAction(nameof(Randevular));
    }

    // Çalışan listesini forma yükle
    private async Task LoadEmployeesAsync(int? selectedId = null)
    {
        var employees = await db.Employees
            .AsNoTracking()
            .Where(e => e.IsActive)
            .OrderBy(e => e.FullName)
            .ToListAsync();

        ViewBag.Employees = new SelectList(
            employees,
            nameof(Employee.Id),
            nameof(Employee.FullName),
            selectedId);
    }

    // 09.00-19.00 arasındaki müsait saatleri hesapla
    private async Task<List<int>> GetAvailableHoursAsync(
        int employeeId,
        DateTime date)
    {
        var dayStart = date.Date.AddHours(9);
        var dayEnd = date.Date.AddHours(19);

        var appointments = await db.Appointments
            .AsNoTracking()
            .Where(a =>
                a.EmployeeId == employeeId &&
                a.StartAt.HasValue &&
                a.EndAt.HasValue &&
                a.Status != AppointmentStatus.Iptal &&
                a.Status != AppointmentStatus.Reddedildi &&
                a.StartAt.Value < dayEnd &&
                a.EndAt.Value > dayStart)
            .Select(a => new
            {
                StartAt = a.StartAt!.Value,
                EndAt = a.EndAt!.Value
            })
            .ToListAsync();

        var availableHours = Enumerable.Range(9, 10)
            .Where(hour =>
            {
                var slotStart = date.Date.AddHours(hour);
                var slotEnd = slotStart.AddHours(1);

                // Geçmiş saatleri gösterme
                if (slotStart <= DateTime.Now)
                    return false;

                // Aktif bir randevuyla çakışan saatleri gösterme
                return !appointments.Any(a =>
                    a.StartAt < slotEnd &&
                    a.EndAt > slotStart);
            })
            .ToList();

        return availableHours;
    }
}
