-- La aplicacion entra a la base con un usuario limitado: lee y escribe datos, pero no puede
-- borrar tablas, crear usuarios ni cambiar la bitacora. Se puede correr las veces que sea.
\set ON_ERROR_STOP on
SELECT 'CREATE ROLE atlas_app LOGIN' WHERE NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'atlas_app') \gexec
ALTER ROLE atlas_app WITH LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION PASSWORD :'clave';
REVOKE CREATE ON SCHEMA public FROM PUBLIC;
GRANT CONNECT ON DATABASE "Atlas" TO atlas_app;
GRANT USAGE ON SCHEMA public TO atlas_app;
GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO atlas_app;
GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO atlas_app;
ALTER DEFAULT PRIVILEGES IN SCHEMA public GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO atlas_app;
ALTER DEFAULT PRIVILEGES IN SCHEMA public GRANT USAGE, SELECT ON SEQUENCES TO atlas_app;
-- La bitacora solo crece, y la app no toca el registro de migraciones
SELECT 'REVOKE UPDATE, DELETE, TRUNCATE ON "AuditEntries" FROM atlas_app' WHERE to_regclass('public."AuditEntries"') IS NOT NULL \gexec
SELECT 'REVOKE INSERT, UPDATE, DELETE ON "__EFMigrationsHistory" FROM atlas_app' WHERE to_regclass('public."__EFMigrationsHistory"') IS NOT NULL \gexec
