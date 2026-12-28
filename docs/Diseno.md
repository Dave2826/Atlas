# Diseño del sistema interno (Joben's Moda)

Describe la etapa de diseño del 26 de diciembre de 2026. Las pantallas de venta, apartados, vales y
pedidos se agregaron después con el mismo estilo.

Aplica los mockups aprobados al sistema que ya existe. No agrega Vender ni la página pública.
No cambia la base de datos, las migraciones, el inicio de sesión ni las carpetas.

## Reglas

- Todo debe agilizar la captura. Botones y opciones antes que escribir; lo más usado va primero.
- Debe verse bien en celular y en computadora.

## Colores y letras

| Uso | Color |
|---|---|
| Encabezado, selección, acción normal | azul `#1433b0` |
| Acción principal (Nuevo) y avisos | rojo `#c4252b` |
| Guardar y franja del encabezado | verde `#1f6e5a` |
| Fondo y texto | `#f5f6fb` y `#172033` |

Títulos con Fredoka y texto con Inter (Google Fonts). Sin internet se usan las letras del equipo.
El logo de hongo es la propuesta del mockup: `Atlas/wwwroot/img/hongo.svg`.

## Dónde se cambia cada cosa

| Archivo | Qué tiene |
|---|---|
| `Atlas/wwwroot/css/site.css` | Colores, botones, tarjetas y tablas |
| `Atlas/Views/Shared/_Layout.cshtml` | Encabezado, menú y barra de abajo del celular |
| `Atlas/wwwroot/js/site.js` | Botones de opción, alta rápida, botones − y +, búsqueda |

Piezas reutilizables:

- `<select data-chips="marca" data-url="...">` se muestra como botones. Con `data-url` permite "+ Nuevo".
- `.paso` con botones `data-paso="-1"` y `data-paso="1"` es el contador de piezas.
- Una tabla dentro de `.lista` se vuelve tarjetas en pantallas menores a 1200 px. Cada celda usa `data-label`.

## Movimiento

El inicio de sesión y las pantallas tienen animaciones cortas. Se muestran aunque Windows tenga los efectos
apagados, porque así se pidió.

## Qué cambió para quien captura

- Inicio: botón grande de Nuevo producto, buscador, productos activos, piezas y "Por atender"
  (sin precio, sin existencias o con 2 piezas o menos). Antes mostraba usuarios y clientes.
- Nuevo producto: marca y tipo con botones, precio calculado en grande, datos opcionales cerrados.
  Sigue en dos pasos: datos y luego colores, tallas y piezas.
- Piezas: colores con muestra y contador − y + por talla.
- En celular: barra abajo con Inicio, Vender, Productos y Más.

## Cómo se probó (26 de diciembre de 2026)

En una base PostgreSQL temporal, aparte de los datos reales: entrar y salir, todas las pantallas
en 1280, 390 y 320 px de ancho, crear y editar productos, colores y tallas, redondeo a $10,
catálogos, usuarios y los tres roles. 292 revisiones sin fallas y las 8 pruebas automáticas.
El recorrido completo fue un script temporal; no quedó dentro del proyecto.

No se probó: un celular físico, Safari ni Firefox.
