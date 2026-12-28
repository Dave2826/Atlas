# Atlas

Atlas es la plataforma que agrupa mis sistemas: cada uno es una aplicación aparte.

El primero es el sistema interno de **Joben's Moda**, una tienda familiar de ropa en Ciudad de México, y es el
que vive en este repositorio. Reemplaza la libreta y la memoria: cada prenda tiene su etiqueta, y las ventas,
apartados, vales y pedidos quedan registrados.

Versión 1.1. Funciona en una sola computadora, sin internet, y se instala en la tienda desde una memoria USB.
Todavía no está publicado en internet.

| Inicio | Cobrar | Cambiar prenda | Productos |
|---|---|---|---|
| ![Inicio](docs/img/inicio.png) | ![Cobro con cálculo de cambio](docs/img/vender.png) | ![Cambio de prenda](docs/img/cambio.png) | ![Productos](docs/img/productos.png) |

Las capturas usan datos de ejemplo.

## Joben's Moda: qué hace

- **Productos e inventario** por talla y color, con un código y una etiqueta de 4 x 4 cm por cada prenda.
- **Ventas** por código, con efectivo, tarjeta, transferencia o vale, y cálculo del cambio a entregar.
- **Cambios de prenda** dentro de 14 días.
- **Apartados** con abonos y fecha límite; al entregarse cuentan como venta y admiten cambio.
- **Vales** a nombre del cliente, con vencimiento; en una venta se pueden juntar los de varios clientes.
- **Pedidos** de prendas que no hay, y lista para surtir ordenada por prenda.
- **Alta de producto en una pantalla:** se escribe o se dicta y llena el formulario.
- **Etiquetas impresas por adelantado** por talla, para capturar con solo teclear su número.
- **Prendas que salieron malas:** se apartan, y el administrador decide si regresan o se dan de baja.
- **Hojita de apartado** numerada del 1 al 100 para colgar en la prenda.
- **Permiso temporal** para que un trabajador de confianza dé de alta productos.
- **Aviso de poco inventario:** lo que se está acabando sale en Inicio y en la lista para surtir.
- **Instalación desde USB:** instalar, respaldar y restaurar en la computadora de la tienda, sin compilar nada ([guía](deploy/usb/LEEME.txt)).
- **Gastos:** por categoría, con la ganancia después de gastos en el reporte.
- **Caja:** apertura con $500 de cambio, salidas de dinero y cierre con diferencias.
- **Meta de la renta:** el administrador anota lo que aparta cada día.
- **Horarios** de entrada y salida, y **reporte de ventas** con descarga para Excel.
- **Permisos** por rol (trabajador, encargada, administrador) y **bitácora** de los cambios delicados.
- **Límite de intentos** de contraseña.
- **Avisos para el administrador:** faltantes de caja, vales a mano, devoluciones, contraseñas rechazadas.

## Seguridad

- La app entra a la base con un usuario limitado: no puede borrar tablas ni cambiar la bitácora.
- Un vale solo nace con dinero que se cuenta en la caja, o lo copia el administrador de la libreta.
  Con tarjeta o transferencia lo registra la encargada.
- Cerrar sesión invalida las copias de la sesión en todos los aparatos de esa persona.
- Los formularios solo aceptan los campos que muestran, y no se revela si un usuario existe.
- El navegador solo ejecuta código de Atlas (Content Security Policy) y los botones que quitan algo preguntan antes.
- Al publicarla detrás del proxy de un hosting: `Atlas__BehindProxy=true` y `ATLAS_HOSTS=tu-dominio`.

Pensado para capturar rápido desde el celular: botones antes que escribir.

## Con qué está hecho

ASP.NET Core MVC (.NET 10), Entity Framework Core 10, PostgreSQL 18, Bootstrap 5, JavaScript sin frameworks,
Docker Compose y xUnit.

## Correrlo en tu computadora

Necesitas Docker Desktop, el SDK de .NET 10 y la herramienta de EF Core (`dotnet tool install --global dotnet-ef`).

1. Copia `.env.example` como `.env`. Pon una contraseña para la base (las dos líneas, solo letras y números),
   otra en `ATLAS_APP_PASSWORD` (el usuario limitado de la app)
   y en `Atlas__AdminPassword` la contraseña inicial de `admin` (mínimo 10 caracteres).
2. Levanta la base y crea las tablas:

   ```powershell
   docker compose up -d --wait
   dotnet ef database update --project Atlas.csproj
   ```

3. Levanta Atlas y entra en http://localhost:5080 con el usuario `admin`:

   ```powershell
   docker compose --profile app up -d --build --wait
   ```

Para cargar el catálogo de ejemplo, respaldos y apagado: [docs/Docker.md](docs/Docker.md).

## Pruebas

```powershell
dotnet test Atlas.sln
```

Con Docker encendido. Cubren las reglas de precios, textos, fechas y vales; los flujos de caja, apartados,
vales, cambios y pedidos contra un PostgreSQL desechable; y quién puede desactivar productos.
GitHub los corre en cada cambio, junto con la revisión de seguridad y de contraseñas
([revisiones](docs/Revisiones.md)).

## Carpetas

| Carpeta | Contenido |
|---|---|
| `Atlas/` | La aplicación web (controladores, vistas, modelos, datos) |
| `Migrations/` | Cambios de la base de datos |
| `tests/Atlas.Tests/` | Pruebas automáticas |
| `database/` | Catálogo inicial |
| `deploy/usb/` | Instalación, respaldo y restauración desde una memoria USB |
| `scripts/` | Respaldo de la base y armado de la memoria USB |
| `docs/` | [Documentación](docs/README.md): reglas del negocio, arquitectura, decisiones y plan |

## Qué sigue

Publicación en internet. Después, una aplicación aparte para clientes. El detalle está en el [roadmap](docs/Roadmap.md).
