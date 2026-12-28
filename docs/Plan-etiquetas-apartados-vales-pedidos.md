# Plan: etiquetas, apartados, vales, pedidos y surtido

Fecha: 2026-12-26. Fuentes: Documento maestro de análisis (v0.1), Historia de Atlas, documento base y respuestas de Viper.

> Documento de planeación. Las reglas vigentes y los permisos están en
> [reglas del negocio](Business/BusinessRules.md).

## Estado en la versión 1.0
| Tema | Pantallas |
|---|---|
| Etiquetas, clientes, venta por código, apartados, vales, pedidos, lista de surtido, bitácora | Hechas |
| Caja (apertura, cierre, gastos) | Hecha |

## Etiquetas (hecho)
- Cada prenda tiene su propio código `JOB-000254` (tabla `ProductPieces`, migración `AddProductPieces`).
- Desde un producto: "Imprimir etiquetas". Se eligen códigos (todos, ninguno o uno por uno).
- Etiqueta de 4 x 4 cm: talla grande; precio, código y color chicos; hongo y "Joben's Moda" de fondo.
  En hoja carta caben 30. El buscador de Productos encuentra por código.
- Si se baja una cantidad a mano, se dan de baja los códigos más nuevos de esa talla y color.
  Hay que quitar la etiqueta que corresponda. Vendiendo por código esto no pasa.
- Falta: código de barras (cuando haya lector).

## Cómo imprimir sin impresora propia
Guardar como PDF (opción "Imprimir") y llevarlo a una papelería: hoja carta de cartulina opalina,
al 100%, y recortar. 300 prendas son 10 hojas. Preguntar el precio por hoja (no se encontró un precio
confiable en internet). Una impresora de etiquetas conviene solo si imprimir fuera resulta molesto o caro.

## Cómo sujetar la etiqueta
La grapa puede jalar o marcar la tela. Lo usual es una pistola etiquetadora con plastiflechas; hay de
aguja fina para tela delicada (en Mercado Libre se ven desde unos $80; las de aguja fina cuestan más).
Probar primero en una prenda que no importe.

## Cómo se usa
- **Vender:** teclear el número de la etiqueta, elegir cliente (solo necesario para usar vale) y cobrar.
  Lo que no se ponga como tarjeta, transferencia o vale se cuenta como efectivo. La prenda sale del inventario.
- **Paga con:** al cobrar se escribe (o se toca el billete) y se ve cuánto dar de cambio; queda guardado en la venta.
- **Cambio de prenda** (desde la venta, "Cambiar o devolver"): 14 días; un trabajador puede hacerlo; después solo
  el administrador. La prenda debe traer etiqueta y tener bien cierre y botones. Sin prenda nueva: vale por lo que pagó.
  Más cara: paga la diferencia. Más barata: la diferencia queda en vale.
- **Apartar:** código, cliente y lo que deje. Se abona desde el apartado; al liquidarse se entrega.
  Uno vencido no se cancela solo: aparece en Inicio para que alguien dé más tiempo o lo cancele.
- **Vales:** "Nuevo vale" sirve también para pasar los de la libreta.
- **Pedidos:** se anota qué, quién y para cuándo. Al llegar, se captura la prenda como producto y se liga
  con su código. Si el cliente dejó dinero se le guarda; si no, queda en exhibición.
- **Lista para surtir:** pedidos sin conseguir agrupados por prenda y productos agotados. Se puede imprimir.
- **Bitácora** (solo administrador): quién hizo cada cambio delicado, quién lo autorizó y las contraseñas rechazadas.

## Reglas confirmadas (2026-12-26)

| Regla | Origen |
|---|---|
| Vale: dinero a nombre del cliente; se acumula; sirve para comprar, apartar o liquidar | Documentos |
| Vence a los 60 días (aprox. 2 meses); el administrador puede extender o reactivar | Documentos |
| Apartado sin liquidar: la prenda regresa y el dinero se vuelve vale | Documentos y Viper |
| Devolver dinero solo con autorización del administrador, en casos muy fuertes | Documentos y Viper |
| Apartado: 1 mes; 15 días del 15 de diciembre al 6 de enero | Documentos |
| Abonos parciales hasta liquidar; entonces se entrega la prenda | Documentos y Viper |
| Anticipo recomendado desde $50, no obligatorio (clientes de confianza) | Viper, nuevo |
| Si el cliente cancela el apartado, su dinero pasa a vale | Viper, nuevo |
| Al encargar una prenda el cliente puede dejar dinero (nada, parte o todo) y se le hace un vale con nombre, fecha y cantidad | Viper, nuevo |
| Pedido: quién, qué y para cuándo; se surte el sábado de madrugada y la prenda está hacia las 12 o 13 h | Viper, nuevo |
| Cuando llega la prenda se captura, se liga al pedido y el cliente paga el resto | Viper, nuevo |
| Pedido: Pendiente, Buscado, Encontrado, Notificado, Entregado, Cancelado; máximo 3 intentos | Documentos |
| Si el pedido no se consigue o se cancela, el dinero se queda en el vale | Viper, nuevo |
| La prenda encargada con dinero se guarda el tiempo necesario; sin dinero sale a exhibición | Viper, nuevo |
| Cada vez que deja dinero, sus vales vigentes se renuevan desde esa fecha | Viper, nuevo |
| El precio del pedido es aproximado; si llega más cara se le avisa | Viper, nuevo |

## Permisos
| Acción | Trabajador | Encargada | Administrador |
|---|---|---|---|
| Capturar ventas, clientes, apartados, abonos y pedidos | Sí | Sí | Sí |
| Prórrogas, descuentos, cancelar | Pide autorización | Sí | Sí |
| Devolver dinero, cambiar precios, borrar | Pide autorización | No | Sí |

"Pide autorización": el administrador pone su contraseña ahí mismo. Queda registrado quién y cuándo.

## La lista de surtido desde fuera de casa
No es un sistema aparte: es una pantalla de Atlas. Pero hoy Atlas solo abre en esta computadora
(`localhost`), ni siquiera desde un celular en la misma red. Para verla al surtir hay que
publicarlo en internet (la fase de hosting). Mientras, se puede imprimir.

## Para después (no se toca aún)
La aplicación para clientes usará la misma base mediante una API: verá disponibles (existencias menos
apartadas) y podrá apartar. Por eso los apartados deben descontar disponibilidad desde el inicio.

## Pendiente

- Código de barras cuando haya lector.
- Publicar en internet (ver [roadmap](Roadmap.md)).
