# Base de datos

PostgreSQL 18 con Entity Framework Core 10 (Npgsql), enfoque code-first. La cadena de conexión
se lee de `.env` o de las variables de entorno.

## Tablas principales

| Grupo | Tablas |
|---|---|
| Acceso | `Users`, `Roles`, `AuditEntries`, `Shifts` |
| Catálogo | `Departments`, `ProductTypes`, `Sizes`, `ProductTypeSizes`, `Brands` |
| Inventario | `Products`, `ProductSizeStocks`, `ProductPieces`, `PreprintedLabels` |
| Ventas | `Sales`, `SaleDetails`, `SalePayments` |
| Apartados | `Layaways`, `LayawayItems`, `LayawayPayments` |
| Vales y pedidos | `Customers`, `Vouchers`, `VoucherTransactions`, `SpecialOrders` |
| Renta | `RentGoals`, `RentSavings` |
| Caja | `CashSessions`, `Expenses` |

## Relaciones

```
Department 1--N ProductType 1--N Product 1--N ProductSizeStock 1--N ProductPiece
Product N--1 Brand           ProductType N--N Size
Customer 1--N Sale, Layaway, Voucher, SpecialOrder
Sale 1--N SaleDetail, SalePayment
Layaway 1--N LayawayItem, LayawayPayment
Voucher 1--N VoucherTransaction
```

## Convenciones

- Tablas en plural y en inglés; llaves `{Entidad}Id`.
- Las relaciones usan `Restrict` para no borrar historia en cascada ([ADR-004](../ADR/ADR-004-RestrictDeleteBehavior.md)).
- Los catálogos se desactivan con `IsActive`.
- Las fechas se guardan en UTC y se muestran en hora de Ciudad de México.

## Cambiar el esquema

```powershell
dotnet ef migrations add NombreDelCambio --project Atlas.csproj
```

Haz un respaldo antes de aplicarlo (`scripts/Backup-Atlas.ps1`) y luego:

```powershell
dotnet ef database update --project Atlas.csproj
```

La lista de migraciones está en la carpeta `Migrations/`.

## Usuario de la aplicación

La app no entra como dueña de la base, sino como `atlas_app` (`deploy/db/usuario-app.sql`): lee y escribe datos,
pero no cambia la estructura ni edita o borra la bitácora. El servicio `permisos` de Docker Compose lo prepara
al levantar Atlas. Las migraciones se aplican con el usuario `postgres`.
