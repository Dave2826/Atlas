# Roadmap de Atlas

Actualizado: 2026-12-27. La versión 1.0 está marcada en Git (`v1.0`). Primero el sistema interno; la aplicación para clientes va después y por separado.

## Hecho

| Área | Incluye |
|---|---|
| Base | ASP.NET Core MVC, PostgreSQL, migraciones, inicio de sesión, roles, Docker, respaldos |
| Catálogos | Departamentos, tipos de prenda, marcas, tallas y guía de tallas |
| Productos | Precio sugerido, existencias por talla y color, etiqueta y código por prenda |
| Operación | Ventas, cambio a entregar, cambios de prenda, apartados, vales, pedidos, lista de surtido |
| Control | Autorización con contraseña, bitácora, usuarios, horarios, reporte de ventas, meta de la renta, caja del día, gastos, límite de intentos |
| Entrega | Instalación, respaldo y restauración desde USB; pruebas automáticas y revisiones en GitHub |

## Sigue

1. Publicar en internet (primero: que el límite de intentos vea la dirección real de cada persona, no la del hosting) con HTTPS y respaldos fuera de la computadora de la tienda.

## Pendiente de la versión 1

- Probar la memoria USB en la computadora de la tienda.
- Una caja que se quedó abierta un día anterior no se puede cerrar después.

## Más adelante

- Reporte de inventario.
- Etiquetas impresas por adelantado y lector de código de barras (ver [propuestas](Propuestas-etiquetas-codigo-marcas.md)).
- Proveedores.
- Aplicación para clientes, mediante una API sobre la misma base.
- Recordatorios por WhatsApp.
- Varias tiendas o uso por otros comercios.
