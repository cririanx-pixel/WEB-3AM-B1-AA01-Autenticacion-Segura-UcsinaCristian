-- =====================================================================
-- Script 2: consultas de verificación. Ejecutar DESPUÉS de correr la
-- aplicación al menos una vez (para que existan las tablas).
-- Todos los datos de prueba son FICTICIOS.
-- =====================================================================
USE AutenticacionSeguraDB;
GO

-- Roles creados por el seeding (esperado: Administrador y Cliente)
SELECT Id, Name FROM dbo.AspNetRoles;

-- Usuarios con su rol, estado y bloqueo.
-- InicioHash muestra que la contraseña NO está en texto legible (hash PBKDF2 de Identity).
SELECT  u.Email,
        u.NombreCompleto,
        r.Name              AS Rol,
        u.Activo,
        u.AccessFailedCount AS IntentosFallidos,
        u.LockoutEnd        AS BloqueadoHasta,
        LEFT(u.PasswordHash, 12) + '...' AS InicioHash
FROM dbo.AspNetUsers u
LEFT JOIN dbo.AspNetUserRoles ur ON ur.UserId = u.Id
LEFT JOIN dbo.AspNetRoles r      ON r.Id = ur.RoleId
ORDER BY u.Email;

-- Administradores activos (nunca debe quedar en 0)
SELECT COUNT(*) AS AdministradoresActivos
FROM dbo.AspNetUsers u
JOIN dbo.AspNetUserRoles ur ON ur.UserId = u.Id
JOIN dbo.AspNetRoles r      ON r.Id = ur.RoleId
WHERE r.Name = N'Administrador' AND u.Activo = 1;
GO
