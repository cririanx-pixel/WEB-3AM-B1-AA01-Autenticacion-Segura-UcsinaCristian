-- =====================================================================
-- AA01 - Módulo integral de autenticación y seguridad (SQL Server)
-- Script 1: crea la base de datos vacía.
-- Las tablas (AspNetUsers, AspNetRoles, AspNetUserRoles, ...) las crean
-- las MIGRACIONES de Entity Framework Core (ver README.md), o la propia
-- aplicación al arrancar (DatosIniciales.InicializarAsync).
-- =====================================================================
IF DB_ID(N'AutenticacionSeguraDB') IS NULL
BEGIN
    CREATE DATABASE AutenticacionSeguraDB;
END
GO
