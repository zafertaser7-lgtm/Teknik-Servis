
using Microsoft.EntityFrameworkCore;
using TeknikServis.Models;

namespace TeknikServis.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<ServiceTicket> Tickets => Set<ServiceTicket>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Part> Parts => Set<Part>();
    public DbSet<TicketPart> TicketParts => Set<TicketPart>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<Employee> Employees => Set<Employee>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Kullanıcı tablosu
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");

            entity.HasKey(u => u.Id);

            entity.Property(u => u.UserName)
                .HasMaxLength(50)
                .IsRequired();

            entity.HasIndex(u => u.UserName)
                .IsUnique();

            entity.Property(u => u.FirstName)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(u => u.LastName)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(u => u.PhoneNumber)
                .HasMaxLength(20);

            entity.Property(u => u.PasswordHash)
                .IsRequired();

            entity.Property(u => u.Role)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(u => u.CreatedAt)
                .IsRequired();
        });

        // Çalışan tablosu
        modelBuilder.Entity<Employee>(entity =>
        {
            entity.ToTable("Employees");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.FullName)
                .HasMaxLength(100)
                .IsRequired();
        });

        // Randevu tablosu
        modelBuilder.Entity<Appointment>(entity =>
        {
            entity.ToTable("Appointments");

            entity.HasOne(a => a.Employee)
                .WithMany(e => e.Appointments)
                .HasForeignKey(a => a.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(a => new
            {
                a.EmployeeId,
                a.StartAt
            })
                .HasDatabaseName("UX_Appointments_Employee_StartAt_Active")
                .IsUnique()
                .HasFilter(
                    "[EmployeeId] IS NOT NULL AND " +
                    "[StartAt] IS NOT NULL AND " +
                    "[Status] <> 2 AND [Status] <> 3"
                );
        });
    }
}
