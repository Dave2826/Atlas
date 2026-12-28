# Arquitectura de Atlas

ASP.NET Core MVC (.NET 10) con Entity Framework Core y PostgreSQL. Una sola aplicación web que
se ejecuta en Docker.

## Cómo está organizado

| Carpeta (`Atlas/`) | Responsabilidad |
|---|---|
| `Controllers/` | Peticiones, validaciones y flujo. Los de operación heredan de `StoreController` |
| `Services/StoreService.cs` | Lo que comparten venta, apartado, pedido y vale: piezas, clientes, vales, autorización, bitácora |
| `Models/Entities/` | Entidades de la base |
| `Models/Shared/` | Reglas sin base de datos (precios, fechas, textos, roles) |
| `Models/ViewModels/` | Datos de formularios y pantallas |
| `Data/` | `DbContext`, configuración Fluent API, arranque de `admin` y validación de sesión |
| `Views/`, `wwwroot/` | Razor, Bootstrap 5, CSS y JavaScript propios |

Los controladores usan `AtlasDbContext` directamente; no hay capa de repositorios.
Las migraciones están en `Migrations/`, en la raíz. Las pruebas están en `tests/Atlas.Tests/`; las que usan
base de datos levantan un PostgreSQL desechable con Testcontainers.

## Seguridad

- Inicio de sesión con cookie; contraseñas con BCrypt.
- La sesión se revisa en cada petición: si el usuario se desactiva o cambia su rol o contraseña, se cierra.
- Los permisos se comprueban en el servidor. Algunas acciones piden la contraseña de quien puede autorizarlas.
- Token anti-falsificación en los formularios.
- Las contraseñas y la cadena de conexión van en `.env`, que no se sube a Git.
- Cinco contraseñas incorrectas seguidas obligan a esperar 15 minutos (`Services/AttemptLimiter.cs`).
- La sesión lleva un número de versión: al cerrar sesión, las copias de la cookie dejan de servir.
- Cabeceras de seguridad y Content Security Policy (`Configuration/SecurityHeaders.cs`).
- La app entra a la base con el usuario limitado `atlas_app`.
- Pendiente al publicar: HTTPS, `Atlas__BehindProxy=true` y `ATLAS_HOSTS` con el dominio.

## Datos que no se deben duplicar ni perder

- El inventario vive en `ProductSizeStock`; cada prenda física es un registro en `ProductPieces`.
- Nada con historia se borra: se desactiva o se marca como devuelto.
- Un apartado entregado se registra como venta sin pagos: el dinero ya está en sus abonos.
- Vender o gastar dos veces lo mismo se evita con control de concurrencia en piezas, existencias y vales.

## Principios

1. Una sola fuente de verdad por dato. Excepción consciente: lo cobrado en una venta se guarda como se cobró.
2. Atlas recomienda, el administrador decide.
3. La lógica de negocio va en el servidor; el navegador solo ayuda a capturar.
4. Simple antes que complejo. Las capas se agregan cuando hagan falta.
5. Se diseña para la tienda primero y para el código después.

Las decisiones con su motivo están en [ADR](ADR/README.md).
