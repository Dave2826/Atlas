# Atlas en local con Docker

PostgreSQL corre en Docker. La aplicación corre con `dotnet run`.

## Primera vez

1. Abre Docker Desktop.
2. Copia `.env.example` como `.env` y pon tu contraseña en las dos líneas.
3. Levanta la base: `docker compose up -d --wait`
4. Si la base está vacía:
   - Crea las tablas: `dotnet ef database update`
   - Pon en `.env` la variable `Atlas__AdminPassword` (mínimo 10 caracteres). Es la contraseña inicial de `admin`.
5. Arranca la app: `dotnet run --project Atlas.csproj --launch-profile http`

## Cada día

```
docker compose up -d --wait
dotnet run --project Atlas.csproj --launch-profile http
```

`docker compose stop` apaga la base y conserva los datos.

## Cuidado

- `docker compose down -v` y borrar el volumen `atlas_atlas-db` eliminan todos los datos.
- El archivo `.env` tiene contraseñas y no se sube a Git.
- La base escucha solo en esta PC, puerto 5433.
