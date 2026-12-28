# Propuestas por decidir (2026-12-26)

Nada de esto está construido todavía.

## Etiquetas impresas por adelantado (idea de Viper, ya construida)
Hoy el sistema crea el código al capturar la prenda y después hay que imprimirlo. Sin impresora en la
tienda eso frena la captura. La propuesta es voltearlo:

1. En casa se imprimen hojas con códigos ya numerados y la talla grande (por ejemplo 1000: varias de cada talla).
2. Se recortan y se llevan a la tienda.
3. Al capturar, se eligen prenda y color y se teclean los números que se pusieron (101 a 105).
   La talla la sabe el sistema por el número. No importa el orden.
4. El precio va en una estampita de etiquetadora de precios, pegada sobre la etiqueta. Si el precio cambia,
   se pone otra estampita; el sistema sigue siendo el que cobra.

Cambios necesarios: poder crear códigos "libres" (sin prenda), una pantalla para imprimirlos por talla y
otra forma de capturar. Requiere un cambio en la base de datos.

Por decidir: cuántas etiquetas de cada talla en la primera tanda.

## Código interno
Son dos cosas distintas:
- **Código de etiqueta** (`JOB-000254`): uno por prenda, automático. Es el que se usa para vender y apartar.
- **Código interno:** un campo libre y opcional del producto (el modelo), que hoy no se usa para nada.

Recomendación: no hacerlo obligatorio y quitarlo de la pantalla. Así no se escribe nada a mano.

## Marcas que se podrían agregar (no agregadas)
De búsqueda en internet, como proveedores: Baby Jeans, Trapitos Finos, Kiss, Beiby Joe (bebé y niños);
Lyon (mezclilla de caballero y niño). No se comprobó cuáles se venden en la tienda.

De conocimiento general, sin verificar: Cuidado con el Perro, Cimarrón, Seven, Breton, Weekend, Jeanious,
Aldo Conti, Bruno Magnani, Ivonne, Shasa, C&A.

Genéricas: Nacional, Importada, Maquila local (además de "Sin marca").
