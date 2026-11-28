# WEB-[3AM / 3BM / 3AN]-B1-AA01-AutenticacionSegura-[ApellidoNombre]

Programación Web I — Instituto Superior Tecnológico Cordillera — **AA01: Módulo integral de autenticación y seguridad**
(caso de estudio: Mantenimiento Automotriz). Solo incluye el módulo de identidad; no incluye la página institucional ni el CRUD de AD01.

- **Tecnologías:** ASP.NET Core MVC (Razor) · .NET 10 · SQL Server · Entity Framework Core · ASP.NET Core Identity · Bootstrap 5 (CDN)
- **Arquitectura de 3 capas (carpetas dentro de un solo proyecto):**

```
AutenticacionSegura.slnx
AutenticacionSegura/
├── Controllers/      Presentación: Home, Cuenta, Perfil, Admin (ligeros, sin reglas ni consultas)
├── Views/            Presentación: vistas Razor + Bootstrap (Shared, Home, Cuenta, Perfil, Admin)
├── Models/           Usuario (IdentityUser), RolesApp, ViewModels con validaciones
├── Negocio/          Servicios: AutenticacionServicio, UsuarioServicio, IEmailService, ResultadoOperacion
├── Datos/            AppDbContext (Identity + EF Core), UsuarioRepositorio, DatosIniciales (seeding)
├── Infraestructura/  EmailService (SMTP real) + EmailOptions
├── Program.cs        Identity, cookies, antiforgery, inyección de dependencias
└── appsettings.json  SIN secretos
BaseDatos/            Scripts SQL de preparación y verificación
```

## 1. Requisitos

- Visual Studio 2026 con la carga de trabajo **ASP.NET y desarrollo web** y **.NET 10 SDK**.
- SQL Server (la cadena de conexión usa `.\SQLEXPRESS` con autenticación de Windows, igual que `Vehiculo3CapasAM`). Si su instancia es otra, cambie `ConnectionStrings:AutenticacionConnection` en `appsettings.json`.
- Una cuenta de correo **de prueba** con SMTP (ver sección 3).

## 2. Puesta en marcha

1. Abra `AutenticacionSegura.slnx` en Visual Studio y espere la restauración de paquetes NuGet.
2. (Opcional) Ejecute `BaseDatos/01_CrearBaseDeDatos.sql` en SSMS para crear la base vacía. EF Core también la crea si no existe.
3. **Cree la migración** (la hace usted una vez; el repositorio debe incluir la carpeta `Migrations/` resultante).
   - En Visual Studio: *Herramientas → Administrador de paquetes NuGet → Consola del Administrador de paquetes*:
     ```powershell
     Add-Migration InicialIdentity
     Update-Database
     ```
   - O con la CLI (una sola vez: `dotnet tool install --global dotnet-ef`), desde la carpeta del proyecto:
     ```bash
     dotnet ef migrations add InicialIdentity
     dotnet ef database update
     ```
   - Para generar el script SQL del esquema (entregable): 
     ```bash
     dotnet ef migrations script --idempotent -o ../BaseDatos/03_EsquemaIdentity.sql
     ```
4. Configure los secretos (sección 3) y ejecute con el perfil **https** (F5).
5. Al arrancar, la aplicación aplica migraciones pendientes, crea los roles `Cliente` y `Administrador` y el administrador inicial (seeding).

## 3. Secretos (User Secrets, nunca en `appsettings.json`)

Desde la carpeta del proyecto (la que contiene el `.csproj`; el `UserSecretsId` ya está en el `.csproj`):

```bash
dotnet user-secrets set "AdminInicial:Correo"   "admin.ficticio@ejemplo.com"
dotnet user-secrets set "AdminInicial:Password" "<contraseña-del-admin-de-prueba>"
dotnet user-secrets set "Correo:Usuario"        "[correo_de_prueba@ejemplo.com]"
dotnet user-secrets set "Correo:Password"       "<clave-de-aplicacion-SMTP>"
dotnet user-secrets list
```

La contraseña del admin debe cumplir la política (8+ caracteres, mayúscula, minúscula y número).
En Visual Studio también: clic derecho en el proyecto → **Administrar secretos de usuario**.

**Configuración del correo (`appsettings.json`, sin secretos):** `Correo:Host = smtp.gmail.com`, `Correo:Puerto = 587`, `Correo:NombreRemitente`. 
Con Gmail se necesita activar la verificación en dos pasos y crear una **contraseña de aplicación** (no la contraseña normal de la cuenta); esa clave va en `Correo:Password`. Con otro proveedor (Outlook, Brevo, etc.) cambie `Host`/`Puerto` y use sus credenciales SMTP. Se usa una cuenta de prueba, nunca una personal importante.

En un servidor, en lugar de User Secrets se usan variables de entorno con doble guion bajo: `Correo__Password`, `Correo__Usuario`, `AdminInicial__Password`, `AdminInicial__Correo`.

## 4. Usuarios de prueba (FICTICIOS)

| Usuario | Rol | Cómo se crea |
|---|---|---|
| `admin.ficticio@ejemplo.com` (FICTICIO) | Administrador | Seeding con los User Secrets `AdminInicial:*` |
| `cliente1.ficticio@ejemplo.com` (FICTICIO) | Cliente | Formulario de registro |
| `cliente2.ficticio@ejemplo.com` (FICTICIO) | Cliente | Formulario de registro |
| `[correo_de_prueba@ejemplo.com]` | Cliente | Formulario de registro (buzón **real** para probar la recuperación) |

No se publican contraseñas en el repositorio: cada quien define las suyas al registrar o en los secretos. Las contraseñas **nunca** se insertan por SQL (se guardan como hash PBKDF2 generado por Identity).

## 5. Cookie de sesión vs. cookie persistente

Configuración (`Program.cs`): nombre `AutenticacionSegura.Auth`, `HttpOnly`, `Secure` (solo HTTPS) y `SameSite=Lax`.

| | Sin «Recordarme» | Con «Recordarme» |
|---|---|---|
| Tipo de cookie | **De sesión** (sin fecha de vencimiento) | **Persistente** (con `Expires`) |
| Al cerrar el navegador | Normalmente se borra (algunos navegadores restauran sesiones y pueden conservarla) | Se conserva |
| Vigencia | 30 min de inactividad (renovación deslizante) | 7 días |

Los valores se ajustan en `appsettings.json` → `Seguridad` (`SesionMinutos`, `RecordarmeDias`). 
Se ve en el navegador: F12 → *Application/Almacenamiento* → *Cookies* → columna **Expires / Max-Age**: «Session» (sesión) o una fecha (persistente).

## 6. `localhost` vs. despliegue público

- `https://localhost:7292` solo existe en **el equipo donde corre la aplicación**. El enlace de recuperación que llega por correo usa el host desde el que se pidió, así que solo abre en ese mismo equipo mientras la app esté corriendo. Para abrirlo desde otro dispositivo, la aplicación debe estar publicada en un servidor con dominio público y HTTPS (por ejemplo Azure App Service), con la cadena de conexión, los secretos SMTP y las credenciales del admin como **variables de entorno** y una base de datos accesible desde el servidor.
- En desarrollo se usa HTTPS local con el certificado de desarrollo de .NET (`dotnet dev-certs https --trust`). La cookie es `Secure`, por eso se debe usar el perfil **https**, no HTTP.

## 7. Medidas de seguridad implementadas

Hash de contraseña con `PasswordHasher` de Identity (PBKDF2 con sal e iteraciones) · política de contraseña (8+, mayúscula, minúscula, número) · correo único · bloqueo temporal tras 3 intentos fallidos durante 5 minutos · mensaje genérico en el login · `[ValidateAntiForgeryToken]` en todos los POST · `[Authorize]` y `[Authorize(Roles = "Administrador")]` en servidor · Acceso denegado (HTTP 403) · token de recuperación con vencimiento (30 min) y de un solo uso · el registro público nunca asigna `Administrador` · no se puede deshabilitar ni quitar el rol al último administrador activo · al deshabilitar una cuenta o cambiar su rol se invalida su sesión · redirección solo a URLs locales tras el login.

## 8. Cómo probar los 14 casos del PDF

Use siempre `https://localhost:7292` y el perfil https.

| N.º | Prueba | Pasos | Resultado esperado |
|---|---|---|---|
| 1 | Registrar Cliente válido | *Registrarse* con datos válidos. Luego ejecute `BaseDatos/02_VerificacionYEvidencias.sql`. | Mensaje de cuenta creada; en `AspNetUsers` aparece el usuario con rol `Cliente`. |
| 2 | Correo duplicado / contraseña inválida | Registre otra vez el mismo correo; luego uno nuevo con contraseña `abc`. | Registro rechazado con mensajes de validación. |
| 3 | Login válido y logout | Inicie sesión; entra a *Mi área*. Pulse *Cerrar sesión* y abra `/Perfil`. | Tras el logout redirige a Login; no se accede sin autenticarse. |
| 4 | Contraseña incorrecta repetida | Falle la contraseña 3 veces seguidas (con un Cliente de prueba). | «Correo o contraseña incorrectos» y, al 3.er intento, bloqueo temporal de 5 min (aun con la clave correcta). |
| 5 | Recuperación por correo real | *¿Olvidó su contraseña?* con `[correo_de_prueba@ejemplo.com]`. | Llega al buzón un mensaje con enlace y aviso de vencimiento (revise también spam). |
| 6 | Restablecer con token válido | Abra el enlace, defina una nueva contraseña, inicie sesión con ella. | Cambio exitoso y login correcto. |
| 7 | Token inválido, vencido o reutilizado | (a) Reutilice el mismo enlace; (b) altere un carácter del token; (c) ponga `TokenRecuperacionMinutos` en 1, pida otro enlace y espere. | Mensaje «el enlace no es válido, ya fue utilizado o ha vencido». |
| 8 | Cliente entra a URL administrativa | Con un Cliente, abra `/Admin/Usuarios`. | Página *Acceso denegado* (403) generada por el servidor. |
| 9 | Administrador cambia rol o estado | Como admin, en *Usuarios* cambie un rol o deshabilite una cuenta. | Se actualiza la tabla; la cuenta deshabilitada pierde la sesión y no puede entrar. Intente deshabilitar o degradar al único admin: se rechaza. |
| 10 | Cliente intenta asignarse Administrador | Con sesión de Cliente, envíe un POST a `/Admin/CambiarRol` (por ejemplo, desde DevTools). | Rechazado: 403 por `[Authorize(Roles)]`; además el servicio valida que quien ejecuta sea administrador. El registro no tiene campo de rol. |
| 11 | Cambio con contraseña actual errónea | *Mi perfil → Cambiar contraseña* con la actual incorrecta. | «La contraseña actual es incorrecta»; no se modifica. |
| 12 | Actualizar y abrir otra pestaña | Con sesión iniciada, recargue (F5) y abra otra pestaña en la misma ventana/perfil. | Sigue autenticado. |
| 13 | Ventana de incógnito | Abra `https://localhost:7292/Perfil` en incógnito. | No hereda la sesión: pide iniciar sesión. |
| 14 | «Recordarme» y logout | Inicie con «Recordarme» y revise la cookie (`Expires` con fecha). Haga logout y pruebe a entrar a `/Perfil`. Repita sin «Recordarme» (cookie *Session*). | Cookie persistente con la caducidad definida; tras el logout no se puede acceder. |

**Evidencia del correo real:** capture el mensaje recibido y el uso del enlace **ocultando el token completo y datos personales**.

## 9. Fuentes y uso de IA

Documentación oficial de Microsoft: ASP.NET Core Identity, cookies de autenticación, `PasswordHasher`, User Secrets y EF Core migrations. Documente el apoyo de IA y los prompts utilizados en el PDF solicitado por el docente.
