using Microsoft.AspNetCore.Authentication.Cookies;
using SisVentasWeb.CapaDatos;
using QuestPDF.Infrastructure;
using System.Globalization;

QuestPDF.Settings.License = LicenseType.Community;

// Formato numerico fijo (punto decimal, coma de miles) independiente
// de la configuracion regional del servidor donde corra la app.
var culturaApp = new CultureInfo("en-US");
CultureInfo.DefaultThreadCurrentCulture = culturaApp;
CultureInfo.DefaultThreadCurrentUICulture = culturaApp;

var builder = WebApplication.CreateBuilder(args);

Conexion.Inicializar(builder.Configuration);

builder.Services.AddRazorPages();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath        = "/Login";
        options.LogoutPath       = "/Login/Logout";
        options.AccessDeniedPath = "/Login";
        options.ExpireTimeSpan   = TimeSpan.FromHours(8);
    });

builder.Services.AddSession(options =>
{
    options.IdleTimeout        = TimeSpan.FromHours(8);
    options.Cookie.HttpOnly    = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseSession();
app.MapRazorPages();

app.MapGet("/", context =>
{
    context.Response.Redirect("/Login");
    return Task.CompletedTask;
});

app.Run();
