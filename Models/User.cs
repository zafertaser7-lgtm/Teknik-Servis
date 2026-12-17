
using System.ComponentModel.DataAnnotations;

namespace TeknikServis.Models;

public class User
{
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    [EmailAddress]
    public string UserName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [MaxLength(20)]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string Role { get; set; } = "Beklemede";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
