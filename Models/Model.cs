using System.ComponentModel.DataAnnotations;
namespace TeknikServis.Models;

public enum TicketStatus { Bekliyor, Inceleniyor, ParcaBekliyor, Hazir, TeslimEdildi }

public class Customer
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string? Email { get; set; }
}
public class Device
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public string Brand { get; set; } = "";
    public string Model { get; set; } = "";
    public string? SerialNumber { get; set; }
}
public class ServiceTicket
{
    public int Id { get; set; }
    public int DeviceId { get; set; }
    public Device? Device { get; set; }
    public string Problem { get; set; } = "";
    public TicketStatus Status { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public List<TicketHistory> History { get; set; } = [];
}
public class TicketHistory
{
    public int Id { get; set; }
    public int ServiceTicketId { get; set; }
    public TicketStatus Status { get; set; }
    public string? Note { get; set; }
    public string ChangedBy { get; set; } = "";
    public DateTime ChangedAt { get; set; } = DateTime.Now;
}
public class NewTicket
{
    [Range(1, int.MaxValue, ErrorMessage = "Müşteri seçin")]
    public int CustomerId { get; set; }
    public string Brand { get; set; } = "";
    public string Model { get; set; } = "";
    public string? SerialNumber { get; set; }
    public string Problem { get; set; } = "";
}

public class Part
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    [Range(0, 100000)] public int Stock { get; set; }
    [Range(0, 100000)] public int MinStock { get; set; } = 3;
    [Range(0, 1000000), System.ComponentModel.DataAnnotations.Schema.Column(TypeName = "decimal(10,2)")]
    public decimal UnitPrice { get; set; }
}

public class TicketPart
{
    public int Id { get; set; }
    public int ServiceTicketId { get; set; }
    public int PartId { get; set; }
    public Part? Part { get; set; }
    public int Quantity { get; set; }
    [System.ComponentModel.DataAnnotations.Schema.Column(TypeName = "decimal(10,2)")]
    public decimal UnitPrice { get; set; }
}

public enum AppointmentStatus
{
    Bekliyor = 0,
    Onaylandi = 1,
    Iptal = 2,
    Reddedildi = 3
}

public class Employee
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string FullName { get; set; } = "";

    public bool IsActive { get; set; } = true;

    public List<Appointment> Appointments { get; set; } = [];
}

public class Appointment
{
    public int Id { get; set; }

    [StringLength(100)]
    public string FullName { get; set; } = "";

    [StringLength(20, MinimumLength = 7)]
    public string Phone { get; set; } = "";

    [StringLength(100)]
    public string DeviceInfo { get; set; } = "";

    [StringLength(500)]
    public string Problem { get; set; } = "";

    public DateTime PreferredDate { get; set; }

    public int? EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public DateTime? StartAt { get; set; }
    public DateTime? EndAt { get; set; }

    [StringLength(500)]
    public string? AdminNote { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public AppointmentStatus Status { get; set; }
}

public class AppointmentCreateViewModel
{
    [Required, StringLength(100)]
    public string FullName { get; set; } = "";

    [Required, StringLength(20, MinimumLength = 7)]
    public string Phone { get; set; } = "";

    [Required, StringLength(100)]
    public string DeviceInfo { get; set; } = "";

    [Required, StringLength(500)]
    public string Problem { get; set; } = "";

    [Required(ErrorMessage = "Çalışan seçin.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir çalışan seçin.")]
    public int? EmployeeId { get; set; }

    [Required(ErrorMessage = "Tarih seçin.")]
    public DateTime? AppointmentDate { get; set; }

    [Required(ErrorMessage = "Saat seçin.")]
    [Range(9, 18)]
    public int? StartHour { get; set; }
}