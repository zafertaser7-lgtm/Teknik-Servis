
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeknikServis.Data;
using TeknikServis.Models;

namespace TeknikServis.Controllers;

[AllowAnonymous]
public class AccountController(
    AppDbContext db,
    IWebHostEnvironment env) : Controller
{
    private readonly PasswordHasher<User> hasher = new();

    // GİRİŞ SAYFASI
    [HttpGet]
    public IActionResult Login()
    {
        return View();
    }

    // KAYIT SAYFASI
    [HttpGet]
    public IActionResult Register()
    {
        return View();
    }

    // GİRİŞ İŞLEMİ
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string userName, string password)
    {
        if (string.IsNullOrWhiteSpace(userName) ||
            string.IsNullOrWhiteSpace(password))
        {
            return Show("Login", "E-posta ve şifre alanlarını doldurun.");
        }

        var email = userName.Trim().ToLowerInvariant();

        var user = await db.Users.FirstOrDefaultAsync(
            u => u.UserName.ToLower() == email);

        if (user == null || string.IsNullOrEmpty(user.PasswordHash))
        {
            return Show("Login", "E-posta veya şifre hatalı.");
        }

        var verification = hasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            password);

        if (verification == PasswordVerificationResult.Failed)
        {
            return Show("Login", "E-posta veya şifre hatalı.");
        }

        // Eski parola hashlerini başarılı girişte güncelle.
        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = hasher.HashPassword(user, password);
            await db.SaveChangesAsync();
        }

        if (user.Role == "Beklemede")
        {
            return Show("Login",
                "Hesabınız yönetici onayı bekliyor.");
        }

        var identity = CreateIdentity(user);

        await HttpContext.SignInAsync(
            "Cookies",
            new ClaimsPrincipal(identity));

        return RedirectToAction("Index", "Home");
    }

    // KAYIT İŞLEMİ
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(
        string userName,
        string password,
        string confirmPassword)
    {
        if (string.IsNullOrWhiteSpace(userName))
        {
            return Show("Register", "E-posta adresinizi girin.");
        }

        var email = userName.Trim().ToLowerInvariant();

        if (email.Length > 50 ||
            !new EmailAddressAttribute().IsValid(email))
        {
            return Show("Register", "Geçerli bir e-posta adresi girin.");
        }

        if (string.IsNullOrWhiteSpace(password) ||
            password.Length < 8 ||
            password.Length > 128)
        {
            return Show("Register",
                "Şifreniz en az 8, en fazla 128 karakter olmalıdır.");
        }

        if (password != confirmPassword)
        {
            return Show("Register", "Şifreler birbiriyle eşleşmiyor.");
        }

        var existingUser = await db.Users.AnyAsync(
            u => u.UserName.ToLower() == email);

        if (existingUser)
        {
            return Show("Register",
                "Bu e-posta adresi zaten kayıtlı.");
        }

        // Geliştirme ortamında ilk kullanıcı yönetici olur.
        // Diğer kullanıcılar yönetici onayını bekler.
        var firstUser = env.IsDevelopment() &&
                        !await db.Users.AnyAsync();

        var user = new User
        {
            UserName = email,
            Role = firstUser ? "Admin" : "Beklemede"
        };

        user.PasswordHash = hasher.HashPassword(user, password);

        db.Users.Add(user);
        await db.SaveChangesAsync();

        return Show(
            "Login",
            firstUser
                ? "Yönetici hesabınız oluşturuldu. Giriş yapabilirsiniz."
                : "Kaydınız başarıyla alındı. Yönetici onayından sonra giriş yapabilirsiniz.");
    }

    // GOOGLE İLE GİRİŞ / KAYIT
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Google()
    {
        return Challenge(
            new AuthenticationProperties
            {
                RedirectUri = "/Account/GoogleDone"
            },
            "Google");
    }

    // GOOGLE GERİ DÖNÜŞ İŞLEMİ
    [HttpGet]
    public async Task<IActionResult> GoogleDone()
    {
        var result = await HttpContext.AuthenticateAsync("External");

        var email = result.Principal?.FindFirstValue(ClaimTypes.Email);

        await HttpContext.SignOutAsync("External");

        if (!result.Succeeded ||
            string.IsNullOrWhiteSpace(email))
        {
            return Show("Login", "Google ile giriş başarısız oldu.");
        }

        email = email.Trim().ToLowerInvariant();

        if (email.Length > 50 ||
            !new EmailAddressAttribute().IsValid(email))
        {
            return Show("Login", "Geçersiz Google e-posta adresi.");
        }

        var user = await db.Users.FirstOrDefaultAsync(
            u => u.UserName.ToLower() == email);

        if (user == null)
        {
            var firstUser = env.IsDevelopment() &&
                            !await db.Users.AnyAsync();

            user = new User
            {
                UserName = email,
                Role = firstUser ? "Admin" : "Beklemede",
                PasswordHash = string.Empty
            };

            db.Users.Add(user);
            await db.SaveChangesAsync();
        }

        // Şifreli hesaba otomatik Google bağlantısı yapılmaz.
        if (!string.IsNullOrEmpty(user.PasswordHash))
        {
            return Show("Login",
                "Bu hesap daha önce şifreyle oluşturulmuş. Lütfen e-posta ve şifrenizle giriş yapın.");
        }

        if (user.Role == "Beklemede")
        {
            return Show("Login",
                "Hesabınız yönetici onayı bekliyor.");
        }

        var identity = CreateIdentity(user);

        await HttpContext.SignInAsync(
            "Cookies",
            new ClaimsPrincipal(identity));

        return RedirectToAction("Index", "Home");
    }

    // ÇIKIŞ İŞLEMİ
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync("Cookies");

        return RedirectToAction("Login");
    }

    // KULLANICI KİMLİĞİ OLUŞTURMA
    private static ClaimsIdentity CreateIdentity(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, user.UserName),
            new(ClaimTypes.Role, user.Role)
        };

        return new ClaimsIdentity(claims, "Cookies");
    }

    // MESAJ GÖSTERME
    private IActionResult Show(string view, string message)
    {
        ViewBag.Message = message;
        return View(view);
    }
}
