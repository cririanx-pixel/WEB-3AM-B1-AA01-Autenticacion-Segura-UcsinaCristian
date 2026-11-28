using AutenticacionSegura.Datos;
using AutenticacionSegura.Infraestructura;
using AutenticacionSegura.Models;
using AutenticacionSegura.Negocio;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Valores de seguridad (configurables en appsettings.json, sección "Seguridad")
int intentosMaximos = builder.Configuration.GetValue<int>("Seguridad:IntentosFallidosMaximos", 3);
int minutosBloqueo = builder.Configuration.GetValue<int>("Seguridad:MinutosBloqueo", 5);
int sesionMinutos = builder.Configuration.GetValue<int>("Seguridad:SesionMinutos", 30);
int diasRecordarme = builder.Configuration.GetValue<int>("Seguridad:RecordarmeDias", 7);
int tokenMinutos = builder.Configuration.GetValue<int>("Seguridad:TokenRecuperacionMinutos", 30);

builder.Services.AddControllersWithViews();

// ---------- Datos: SQL Server + Entity Framework Core ----------
string cadena = builder.Configuration.GetConnectionString("AutenticacionConnection")
    ?? throw new InvalidOperationException("No se encontró la cadena de conexión.");
builder.Services.AddDbContext<AppDbContext>(opciones => opciones.UseSqlServer(cadena));

// ---------- ASP.NET Core Identity ----------
builder.Services.AddIdentity<Usuario, IdentityRole>(opciones =>
{
    // Política de contraseña
    opciones.Password.RequiredLength = 8;
    opciones.Password.RequireDigit = true;
    opciones.Password.RequireLowercase = true;
    opciones.Password.RequireUppercase = true;
    opciones.Password.RequireNonAlphanumeric = false;

    // Correo único
    opciones.User.RequireUniqueEmail = true;

    // Bloqueo temporal por intentos fallidos
    opciones.Lockout.AllowedForNewUsers = true;
    opciones.Lockout.MaxFailedAccessAttempts = intentosMaximos;
    opciones.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(minutosBloqueo);
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders()                       // tokens de recuperación de contraseña
.AddErrorDescriber<DescriptorErroresIdentity>();  // mensajes en español

// Vencimiento del token del enlace de recuperación
builder.Services.Configure<DataProtectionTokenProviderOptions>(o =>
    o.TokenLifespan = TimeSpan.FromMinutes(tokenMinutos));

// Revisa la cookie contra la BD en cada petición: así un usuario deshabilitado
// o con rol cambiado pierde la sesión de inmediato.
builder.Services.Configure<SecurityStampValidatorOptions>(o =>
    o.ValidationInterval = TimeSpan.Zero);

// ---------- Cookie de autenticación ----------
builder.Services.ConfigureApplicationCookie(opciones =>
{
    opciones.Cookie.Name = "AutenticacionSegura.Auth";
    opciones.Cookie.HttpOnly = true;                              // JavaScript no puede leerla
    opciones.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest; // HTTPS si la petición es HTTPS; permite HTTP en pruebas locales
    opciones.Cookie.SameSite = SameSiteMode.Lax;                  // protección contra CSRF entre sitios
    opciones.LoginPath = "/Cuenta/Login";
    opciones.AccessDeniedPath = "/Cuenta/AccesoDenegado";
    opciones.ExpireTimeSpan = TimeSpan.FromMinutes(sesionMinutos);
    opciones.SlidingExpiration = true;

    // Sin "Recordarme": cookie de SESIÓN (se borra al cerrar el navegador, vence tras 'sesionMinutos' de inactividad).
    // Con "Recordarme": cookie PERSISTENTE con fecha de vencimiento de 'diasRecordarme' días.
    opciones.Events.OnSigningIn = contexto =>
    {
        if (contexto.Properties.IsPersistent)
            contexto.Properties.ExpiresUtc = DateTimeOffset.UtcNow.AddDays(diasRecordarme);
        return Task.CompletedTask;
    };
});

builder.Services.AddAntiforgery(opciones =>
{
    opciones.Cookie.Name = "AutenticacionSegura.Antiforgery";
    opciones.Cookie.HttpOnly = true;
    opciones.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    opciones.Cookie.SameSite = SameSiteMode.Lax;
});

// ---------- Correo (SMTP real) ----------
builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection("Correo"));
builder.Services.AddScoped<IEmailService, EmailService>();

// ---------- Capas ----------
builder.Services.AddScoped<UsuarioRepositorio>();
builder.Services.AddScoped<AutenticacionServicio>();
builder.Services.AddScoped<UsuarioServicio>();

var app = builder.Build();

// Migraciones + roles + administrador inicial
using (var alcance = app.Services.CreateScope())
{
    await DatosIniciales.InicializarAsync(alcance.ServiceProvider);
}

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();   // primero quién es el usuario...
app.UseAuthorization();    // ...después qué puede hacer

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();