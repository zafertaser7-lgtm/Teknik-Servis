using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using TeknikServis.Data;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

var auth = builder.Services.AddAuthentication("Cookies")
    .AddCookie("Cookies", o => { o.LoginPath = "/Account/Login"; o.AccessDeniedPath = "/Account/Login"; })
    .AddCookie("External");

// Anahtar girilmişse Google ile giriş açılır
var googleId = builder.Configuration["Google:ClientId"];
if (!string.IsNullOrEmpty(googleId))
    auth.AddGoogle(o =>
    {
        o.ClientId = googleId;
        o.ClientSecret = builder.Configuration["Google:ClientSecret"]!;
        o.SignInScheme = "External";
    });

builder.Services.AddAuthorization(o => o.FallbackPolicy =
    new AuthorizationPolicyBuilder().RequireRole("Admin", "Personel").Build());

var app = builder.Build();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");

const string url = "http://localhost:5050";
app.Lifetime.ApplicationStarted.Register(() =>
    Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }));
app.Run(url);