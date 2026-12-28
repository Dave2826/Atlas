# Reglas del negocio

Reglas confirmadas y ya aplicadas en el sistema. Actualizado: 2026-12-28.

## Productos
- Solo ropa y accesorios de ropa (gorras, pashminas, bufandas, gorros, calcetines).
- El departamento sale del tipo de prenda.
- Precio sugerido: costo más 30%, redondeado hacia arriba a $10. El administrador puede cambiarlo.
- Solo el administrador ve el costo y la ganancia.
- Cada prenda tiene su propio código `JOB-000000`.
- Un producto desactivado ya no se vende ni se aparta, aunque queden piezas. La prenda ya guardada para un
  pedido sí se entrega.

## Ventas y cambios
- Lo que no se capture como tarjeta, transferencia o vale se cobra en efectivo.
- Los descuentos los aplica la encargada o el administrador, o se autorizan con su contraseña.
- Cambio de prenda: 14 días. Lo hace cualquier trabajador; después, solo el administrador.
- La prenda debe traer etiqueta y tener bien el cierre y los botones.
- Sin prenda nueva: vale por lo que pagó. Más cara: paga la diferencia. Más barata: la diferencia queda en vale.

## Apartados
- Duran 1 mes; 15 días si se apartan del 15 de diciembre al 6 de enero.
- Anticipo recomendado desde $50, no obligatorio. Abonos parciales hasta liquidar; entonces se entrega.
- Al entregarse queda como venta de ese día: sale en el reporte y admite cambio por 14 días. El dinero no se
  cuenta otra vez, porque ya se contó en cada abono.
- Uno vencido no se cancela solo: aparece en Inicio para que alguien decida.
- Si se cancela o vence, la prenda regresa y el dinero pasa a vale.

## Vales
- Dinero a nombre del cliente; se acumula y sirve para comprar, apartar o liquidar.
- Al vender o cambiar, elegir un cliente con vale lo descuenta solo y muestra lo que falta. Se puede quitar.
- Vence a los 60 días. La encargada o el administrador pueden extenderlo o reactivarlo.
- Cada vez que el cliente deja dinero, sus vales vigentes se renuevan.
- Devolver dinero solo con autorización del administrador, en casos muy fuertes.
- El dinero que se vuelve vale (vale a mano o anticipo de un pedido) debe contarse: en efectivo, con la caja
  abierta, lo registra cualquiera; con tarjeta o transferencia, solo la encargada o el administrador.
- Pasar un vale de la libreta, sin dinero nuevo, solo lo hace el administrador.

## Pedidos
- Se anota qué, quién y para cuándo. Se surte el sábado.
- La lista para surtir va por prenda, con bebé aparte, porque cada categoría se compra en locales distintos.
  En cada prenda salen primero los que ya dejaron dinero, marcados con "$" (sin la cantidad).
- Estados: pendiente, buscado, encontrado, notificado, entregado o cancelado. Máximo 3 intentos.
- Si el cliente deja dinero se le hace un vale y la prenda se le guarda; si no deja, sale a exhibición y
  cualquiera puede comprarla o apartarla.
- Si no se consigue o se cancela, el dinero se queda en el vale.

## Renta
- El administrador anota cuánto aparta cada día; la meta es la renta del mes.
- El sistema sugiere cuánto guardar por día para llegar a fin de mes.
- Un registro equivocado se quita, no se borra, y queda en la bitácora.

## Surtido
- Un producto con 2 piezas o menos se avisa en Inicio y en la lista para surtir, con las tallas y colores que quedan.

## Gastos
- Categorías: comida, gasolina, casetas, luz, internet, renta, mercancía y otros.
- Los registran el administrador y el supervisor. Lo que sale de la caja lo anota cualquiera en Caja.
- La ganancia después de gastos no resta la mercancía, porque su costo ya se descuenta en cada venta.
- Un gasto no se borra: se marca como quitado.

## Seguridad
- Con 5 contraseñas incorrectas seguidas hay que esperar 15 minutos. Queda en la Bitácora.

## Caja
- La caja se abre cada día con $500 de cambio. La abre quien llegue, contando lo que hay.
- Si hay menos de $500, al abrir o al cerrar, queda reportado con el nombre de quien lo anotó.
- Sacar dinero de la caja se anota con cantidad y motivo.
- Al cerrar se cuenta el efectivo y el sistema calcula si sobra o falta. Solo el administrador puede deshacer un cierre.
- Una caja que se quedó abierta un día anterior se avisa en Inicio y se puede cerrar después.
- El anticipo de un pedido puede ser en efectivo, tarjeta o transferencia; a la caja solo cuenta el efectivo.

## Horarios
- La primera vez que alguien entra al sistema en el día queda como su hora de entrada.
- La salida la marca cada quien con "Marcar salida", que también cierra su sesión.
- Al registrar entrada o salida sale un aviso con la hora. A las 7:50 pm se recuerda cerrar la caja.
- Al cerrar sesión se puede solo cambiar de usuario o marcar la salida.
- Cada persona usa su cuenta. El administrador ve a todos; los demás, lo suyo.

## Reporte de ventas
- Solo lo ve el administrador. Una prenda devuelta ya no cuenta como vendida.
- La ganancia es estimada, con el costo actual de cada producto.

## Permisos

| Acción | Trabajador | Encargada | Administrador |
|---|---|---|---|
| Vender, cambiar prendas, apartar, abonar, anotar pedidos | Sí | Sí | Sí |
| Editar productos y catálogos | No | Sí | Sí |
| Desactivar o reactivar productos | No | No | Sí |
| Descuentos, prórrogas y cancelaciones | Con autorización | Sí | Sí |
| Cambio fuera de plazo, devolver dinero | Con autorización | Con autorización | Sí |
| Ver costo, cambiar precio, administrar usuarios, ver bitácora, renta y reporte de ventas | No | No | Sí |

"Con autorización": quien puede hacerlo escribe su contraseña ahí mismo y queda registrado.

**Permiso de altas.** El administrador puede dárselo a un trabajador de confianza por unas horas o hasta una
hora de hoy. Mientras dure, registra productos nuevos, les pone costo y precio y captura sus piezas. Solo
agrega: no baja ni quita existencias, ni edita o desactiva productos, y cada captura queda en la bitácora. Se apaga solo, se puede quitar antes y queda en la bitácora.

## Hojita de apartado y vales prestados

Al guardar un apartado sale la hojita que se cuelga en la prenda: número del 1 al 100 (al pasar de
100 vuelve a empezar) y el nombre de quien apartó. En una venta se pueden marcar varios clientes
para juntar sus vales; la venta queda a nombre de uno.

## Prendas que salieron malas y tallas

En un cambio se puede marcar "Salió mala" (lo autoriza la encargada o el administrador): no se pide tener bien el cierre y los botones, la prenda queda
apartada y el cliente cambia, recibe vale o espera al proveedor. Una prenda que no se ha vendido también se puede apartar
desde Cambios, sin vale ni dinero. El administrador decide después: si la
cambiaron vuelve a exhibición (o se entrega al que esperaba); si no, se da de baja y el reporte resta su costo.
Cada prenda ofrece solo sus tallas. La tienda no maneja camisas por cuello.

## Alta de producto en una pantalla

Orden: para quién es, prenda, marca, colores y etiquetas, costo. Sin nombre, el producto se llama como
la prenda. Arriba se puede escribir o dictar ("chamarra de caballero Nike costo 200, negras 98 110"):
llena el formulario y avisa lo que no entendió. No guarda nada hasta tocar el botón.

## Etiquetas impresas por adelantado

Se imprimen por talla (pantalla Etiquetas, encargada o administrador) y sus números quedan reservados.
Al capturar, el trabajador escribe los números que puso en cada color; la talla la dice la etiqueta.
El sistema no asigna códigos. El precio se pega aparte. Una etiqueta mal escrita se quita y queda libre.
