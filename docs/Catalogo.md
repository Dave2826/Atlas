# Catálogo inicial y captura de piezas

Fecha: 2026-12-26

## Qué se vende
Ropa de bebé, niñas, niños, dama, caballero y adulto mayor, y accesorios (gorras, pashminas, bufandas,
gorros, calcetines). No hay calzado ni ropa interior (en bebé solo pañaleros), ni blancos o cobijas.

## Carga inicial
`database/catalogo-inicial.sql` agrega departamentos, tallas, prendas con sus tallas usuales,
marcas y 14 productos de ejemplo.
Después, `database/ajustes-2026-12-26.sql` agrega Accesorios y desactiva Blancos y cobijas y las marcas que no se venden. Se puede correr varias veces: no duplica. No borra nada;
los departamentos Ropa, Calzado, Accesorios y los tipos Hombre, Mujer, Infantil quedan inactivos.

Primero un respaldo (`scripts/Backup-Atlas.ps1`), después las migraciones y al final:

```powershell
Get-Content database\catalogo-inicial.sql -Raw -Encoding utf8 | docker exec -i atlas-db-1 psql -U postgres -d Atlas
```

En PowerShell 5.1 hay que poner antes `$OutputEncoding = [Text.UTF8Encoding]::new()` para no dañar los acentos.

## Cambio en la base
Migración `AddProductTypeDepartment`: columna `ProductTypes.DepartmentId` (opcional), como dice ADR-007.

## Cómo se escribe solo
Al guardar (y al salir del campo) el texto queda con mayúscula al inicio; las marcas con mayúscula
en cada palabra. Un 0 dentro de una palabra se cambia por "o" (Torer0 queda Torero).
No corrige ortografía ni acentos. Regla en `Atlas/Models/Shared/TextRules.cs` y su copia en `site.js`.

## Capturar piezas
1. Tocar las tallas (ninguna viene marcada; las menos usadas están en los grupos cerrados).
2. Tocar uno o varios colores, o escribir otro.
3. Por cada color, poner cuántas hay de cada talla y agregar.

## Ejemplos
Los productos de muestra terminan en "(ejemplo)". El administrador los borra todos desde
Productos, botón "Borrar los ejemplos". No toca productos con ventas o apartados.

## Pantalla de detalles
Es la ficha del producto: solo se consulta (datos, precio y piezas por color y talla).

## Usuarios
Cada persona tiene su cuenta: administrador, encargada (Supervisor) y trabajadores (Cajero). Las crea el
administrador en Usuarios. Las contraseñas no se guardan en el repositorio.

## Guía de tallas
Menú "Guía de tallas". Son medidas aproximadas; no hay una norma única y cada marca cambia.
