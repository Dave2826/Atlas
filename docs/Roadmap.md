# Roadmap de Atlas

Actualizado: 2026-12-28. La versión 1.1 está marcada en Git (`v1.1`). Primero el sistema interno; la aplicación para clientes va después y por separado.

## Hecho

| Área | Incluye |
|---|---|
| Base | ASP.NET Core MVC, PostgreSQL, migraciones, inicio de sesión, roles, Docker, respaldos |
| Catálogos | Departamentos, tipos de prenda, marcas, tallas y guía de tallas |
| Productos | Precio sugerido, existencias por talla y color, etiqueta y código por prenda |
| Operación | Ventas, cambio a entregar, cambios de prenda, apartados, vales, pedidos, lista de surtido |
| Control | Autorización con contraseña, bitácora, usuarios, horarios, reporte de ventas, meta de la renta, caja del día, gastos, límite de intentos |
| Captura | Alta en una pantalla, dictado, etiquetas impresas por adelantado, permiso temporal de altas, prendas que salieron malas |
| Seguridad | Base con usuario limitado, cabeceras del navegador, sesiones que se cierran de verdad, reglas para que no se inventen vales |
| Entrega | Instalación, respaldo y restauración desde USB; pruebas automáticas y revisiones en GitHub |

## Sigue

1. Publicar en internet (activando `Atlas__BehindProxy` para que el límite de intentos vea la dirección real) con HTTPS y respaldos fuera de la computadora de la tienda.

## Pendiente de la versión 1

- Probar la memoria USB en la computadora de la tienda.

## Más adelante

- Reporte de inventario.
- Lector de código de barras (ver [propuestas](Propuestas-etiquetas-codigo-marcas.md)).
- Proveedores.
- Aplicación para clientes, mediante una API sobre la misma base.
- Recordatorios por WhatsApp.
- Varias tiendas o uso por otros comercios.
